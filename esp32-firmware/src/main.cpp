#include <Arduino.h>
#include <WiFi.h>
#include <WiFiClientSecure.h>
#include <HTTPClient.h>
#include <ArduinoJson.h>
#include <DHT.h>
#include <Preferences.h>
#include <NimBLEDevice.h>

#include "config.h"
#include "DeviceLogic.h"

#ifndef LED_BUILTIN
#define LED_BUILTIN 2
#endif

#define DHT_PIN 4
#define DHT_TYPE DHT22
#define REED_PIN 5
#define CURRENT_ADC_PIN 34
#define ADC_REFERENCE_MV 3300.0f
#define ADC_MAX 4095.0f
#define ACS_ZERO_CURRENT_MV 1650.0f
#define ACS_SENSITIVITY_MV_PER_A 185.0f

#define SERVICE_UUID "8b5f1d10-6a01-4c50-8f45-0d2a7e6c9001"
#define CONFIG_CHARACTERISTIC_UUID "8b5f1d11-6a01-4c50-8f45-0d2a7e6c9002"

DHT dht(DHT_PIN, DHT_TYPE);
Preferences preferences;
NimBLECharacteristic* configCharacteristic = nullptr;

DeviceConfig deviceConfig;
DeviceLogic logic(deviceConfig);

String bearerToken;
uint32_t lastTelemetryMs = 0;
uint32_t lastStateMs = 0;

struct BufferedRecord {
    char endpoint[48];
    char payload[512];
};
static BufferedRecord buffer[20];
static uint8_t bufferHead = 0;
static uint8_t bufferCount = 0;

void setServiceIndication(bool active) {
    digitalWrite(LED_BUILTIN, active ? HIGH : LOW);
}

void loadConfig() {
    preferences.begin("clinic-iot", false);
    deviceConfig.temperatureMin = preferences.getFloat("tMin", 18.0f);
    deviceConfig.temperatureMax = preferences.getFloat("tMax", 26.0f);
    deviceConfig.humidityMin = preferences.getFloat("hMin", 30.0f);
    deviceConfig.humidityMax = preferences.getFloat("hMax", 70.0f);
    deviceConfig.currentMax = preferences.getFloat("iMax", 2.5f);
    deviceConfig.telemetryIntervalMs =
        preferences.getUInt("interval", 15000);
    logic.setConfig(deviceConfig);
}

void saveConfig() {
    preferences.putFloat("tMin", deviceConfig.temperatureMin);
    preferences.putFloat("tMax", deviceConfig.temperatureMax);
    preferences.putFloat("hMin", deviceConfig.humidityMin);
    preferences.putFloat("hMax", deviceConfig.humidityMax);
    preferences.putFloat("iMax", deviceConfig.currentMax);
    preferences.putUInt("interval", deviceConfig.telemetryIntervalMs);
    logic.setConfig(deviceConfig);
}

class ConfigCharacteristicCallbacks : public NimBLECharacteristicCallbacks {
    void onWrite(NimBLECharacteristic* characteristic, NimBLEConnInfo& connInfo) override {
        String json = characteristic->getValue().c_str();
        JsonDocument doc;
        if (deserializeJson(doc, json) != DeserializationError::Ok)
            return;

        if (doc["temperatureMin"].is<float>())
            deviceConfig.temperatureMin = doc["temperatureMin"];
        if (doc["temperatureMax"].is<float>())
            deviceConfig.temperatureMax = doc["temperatureMax"];
        if (doc["humidityMin"].is<float>())
            deviceConfig.humidityMin = doc["humidityMin"];
        if (doc["humidityMax"].is<float>())
            deviceConfig.humidityMax = doc["humidityMax"];
        if (doc["currentMax"].is<float>())
            deviceConfig.currentMax = doc["currentMax"];
        if (doc["intervalMs"].is<uint32_t>())
            deviceConfig.telemetryIntervalMs = doc["intervalMs"];
        saveConfig();
    }
};

void startBle() {
    NimBLEDevice::init("Clinic-ESP32-1");
    NimBLEServer* server = NimBLEDevice::createServer();
    NimBLEService* service = server->createService(SERVICE_UUID);
    configCharacteristic = service->createCharacteristic(
        CONFIG_CHARACTERISTIC_UUID,
        NIMBLE_PROPERTY::READ | NIMBLE_PROPERTY::WRITE);
    configCharacteristic->setCallbacks(new ConfigCharacteristicCallbacks());
    service->start();
    NimBLEAdvertising* advertising = NimBLEDevice::getAdvertising();
    advertising->addServiceUUID(SERVICE_UUID);
    advertising->start();
}

bool connectWifi() {
    if (WiFi.status() == WL_CONNECTED)
        return true;
    WiFi.mode(WIFI_STA);
    WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
    uint32_t start = millis();
    while (WiFi.status() != WL_CONNECTED && millis() - start < 10000)
        delay(100);
    return WiFi.status() == WL_CONNECTED;
}

bool login() {
    if (!connectWifi())
        return false;

    HTTPClient http;
    if (String(API_BASE_URL).startsWith("https://")) {
        WiFiClientSecure* client = new WiFiClientSecure();
        client->setInsecure();
        if (!http.begin(*client, String(API_BASE_URL) + "/api/auth/login")) {
            delete client;
            return false;
        }
    } else {
        WiFiClient* client = new WiFiClient();
        if (!http.begin(*client, String(API_BASE_URL) + "/api/auth/login")) {
            delete client;
            return false;
        }
    }
    http.addHeader("Content-Type", "application/json");
    JsonDocument request;
    request["email"] = DEVICE_LOGIN_EMAIL;
    request["password"] = DEVICE_LOGIN_PASSWORD;
    String body;
    serializeJson(request, body);
    int code = http.POST(body);
    if (code != 200) {
        http.end();
        return false;
    }
    JsonDocument response;
    deserializeJson(response, http.getString());
    bearerToken = response["accessToken"].as<String>();
    http.end();
    return bearerToken.length() > 0;
}

bool postJson(const char* endpoint, const char* payload) {
    if (WiFi.status() != WL_CONNECTED)
        return false;
    HTTPClient http;
    if (String(API_BASE_URL).startsWith("https://")) {
        WiFiClientSecure* client = new WiFiClientSecure();
        client->setInsecure();
        if (!http.begin(*client, String(API_BASE_URL) + endpoint)) {
            delete client;
            return false;
        }
    } else {
        WiFiClient* client = new WiFiClient();
        if (!http.begin(*client, String(API_BASE_URL) + endpoint)) {
            delete client;
            return false;
        }
    }
    http.addHeader("Content-Type", "application/json");
    http.addHeader("Authorization", "Bearer " + bearerToken);
    int code = http.POST(payload);
    http.end();
    return code == 200 || code == 201;
}

void enqueue(const char* endpoint, const char* payload) {
    if (bufferCount >= 20)
        bufferHead = (bufferHead + 1) % 20;
    else
        bufferCount++;

    uint8_t tail = (bufferHead + bufferCount - 1) % 20;
    strlcpy(buffer[tail].endpoint, endpoint, sizeof(buffer[tail].endpoint));
    strlcpy(buffer[tail].payload, payload, sizeof(buffer[tail].payload));
}

void flushBuffer() {
    while (bufferCount > 0) {
        BufferedRecord& record = buffer[bufferHead];
        if (!postJson(record.endpoint, record.payload))
            break;
        bufferHead = (bufferHead + 1) % 20;
        bufferCount--;
    }
}

void postOrBuffer(const char* endpoint, const char* payload) {
    if (!postJson(endpoint, payload))
        enqueue(endpoint, payload);
}

float readCurrentA() {
    int raw = analogRead(CURRENT_ADC_PIN);
    float voltageMv = raw * ADC_REFERENCE_MV / ADC_MAX;
    float currentA = (voltageMv - ACS_ZERO_CURRENT_MV) / ACS_SENSITIVITY_MV_PER_A;
    return fabsf(currentA) < 0.05f ? 0.0f : fabsf(currentA);
}

void postTelemetry(const char* sensorId, const char* unit, float value) {
    JsonDocument doc;
    doc["sensorId"] = sensorId;
    doc["measuredAt"] = "2026-01-01T00:00:00Z";
    doc["value"] = value;
    doc["unit"] = unit;
    time_t now;
    time(&now);
    tm timeInfo;
    gmtime_r(&now, &timeInfo);
    char iso[24];
    strftime(iso, sizeof(iso), "%Y-%m-%dT%H:%M:%SZ", &timeInfo);
    doc["measuredAt"] = iso;
    String payload;
    serializeJson(doc, payload);
    postOrBuffer("/api/telemetry-readings", payload.c_str());
}

void postState(const char* eventType, const char* state) {
    JsonDocument doc;
    doc["deviceId"] = DEVICE_ID;
    doc["eventType"] = eventType;
    doc["state"] = state;
    time_t now;
    time(&now);
    tm timeInfo;
    gmtime_r(&now, &timeInfo);
    char iso[24];
    strftime(iso, sizeof(iso), "%Y-%m-%dT%H:%M:%SZ", &timeInfo);
    doc["occurredAt"] = iso;
    String payload;
    serializeJson(doc, payload);
    postOrBuffer("/api/device-state-events", payload.c_str());
}

void setup() {
    Serial.begin(115200);
    pinMode(LED_BUILTIN, OUTPUT);
    pinMode(REED_PIN, INPUT_PULLUP);
    analogReadResolution(12);
    dht.begin();
    loadConfig();
    startBle();
    configTzTime("EET-2EEST,M3.5.0/3,M10.5.0/4", "pool.ntp.org");
    connectWifi();
    login();
    postState("Boot", WiFi.status() == WL_CONNECTED ? "Online" : "Offline");
}

void loop() {
    bool networkAvailable = WiFi.status() == WL_CONNECTED && bearerToken.length() > 0;
    if (WiFi.status() == WL_CONNECTED && bearerToken.length() == 0)
        login();

    uint32_t now = millis();
    if (now - lastTelemetryMs >= deviceConfig.telemetryIntervalMs) {
        lastTelemetryMs = now;
        DeviceMeasurement sample{
            dht.readTemperature(),
            dht.readHumidity(),
            readCurrentA(),
            digitalRead(REED_PIN) == LOW
        };
        DeviceMeasurement result = logic.process(
            sample, now, networkAvailable);

        postTelemetry(TEMPERATURE_SENSOR_ID, "C", result.temperatureC);
        postTelemetry(HUMIDITY_SENSOR_ID, "Percent", result.humidityPercent);
        postTelemetry(CURRENT_SENSOR_ID, "A", result.currentA);

        ServiceEvent event = logic.consumeEvent();
        if (event != ServiceEvent::None)
            setServiceIndication(true);
        else
            setServiceIndication(false);

        if (logic.temperatureViolation())
            postState("TemperatureThreshold", "Maintenance");
        if (logic.humidityViolation())
            postState("HumidityThreshold", "Maintenance");
        if (logic.currentViolation())
            postState("CurrentThreshold", "Maintenance");

        flushBuffer();
    }

    if (now - lastStateMs >= 60000) {
        lastStateMs = now;
        postState("Heartbeat", networkAvailable ? "Online" : "Offline");
    }

    delay(10);
}
