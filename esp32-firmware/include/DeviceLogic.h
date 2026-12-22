#pragma once

#include <stdint.h>

struct DeviceConfig {
    float temperatureMin = 18.0f;
    float temperatureMax = 26.0f;
    float humidityMin = 30.0f;
    float humidityMax = 70.0f;
    float currentMax = 2.5f;
    uint32_t telemetryIntervalMs = 15000;
};

struct DeviceMeasurement {
    float temperatureC = 0.0f;
    float humidityPercent = 0.0f;
    float currentA = 0.0f;
    bool reedClosed = false;
};

enum class ServiceEvent : uint8_t {
    None,
    TemperatureOutOfRange,
    HumidityOutOfRange,
    CurrentOutOfRange,
    DoorBecameOpen,
    DoorBecameClosed,
    ConnectionLost,
    ConnectionRestored,
};

class DeviceLogic {
public:
    explicit DeviceLogic(const DeviceConfig& config = {});

    void setConfig(const DeviceConfig& config);
    DeviceMeasurement process(const DeviceMeasurement& sample,
                              uint32_t nowMs,
                              bool networkAvailable);

    bool temperatureViolation() const;
    bool humidityViolation() const;
    bool currentViolation() const;
    uint32_t doorOpenSeconds() const;
    uint32_t doorClosedSeconds() const;
    float consumptionWh() const;
    uint32_t lostMeasurements() const;
    uint32_t bufferedMeasurements() const;

    ServiceEvent consumeEvent();

private:
    DeviceConfig config_;
    bool previousReedClosed_ = false;
    bool doorInitialized_ = false;
    bool hasNetwork_ = true;
    uint32_t lastDoorUpdateMs_ = 0;
    uint32_t doorOpenMs_ = 0;
    uint32_t doorClosedMs_ = 0;
    uint32_t lostMeasurements_ = 0;
    uint32_t bufferedMeasurements_ = 0;
    float currentWh_ = 0.0f;
    float filteredCurrentA_ = 0.0f;
    bool temperatureViolation_ = false;
    bool humidityViolation_ = false;
    bool currentViolation_ = false;
    ServiceEvent pendingEvent_ = ServiceEvent::None;
};
