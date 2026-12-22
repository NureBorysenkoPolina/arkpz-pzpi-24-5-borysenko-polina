#include "DeviceLogic.h"

DeviceLogic::DeviceLogic(const DeviceConfig& config)
    : config_(config) {}

void DeviceLogic::setConfig(const DeviceConfig& config) {
    config_ = config;
}

DeviceMeasurement DeviceLogic::process(const DeviceMeasurement& sample,
                                       uint32_t nowMs,
                                       bool networkAvailable) {
    DeviceMeasurement result = sample;

    filteredCurrentA_ = filteredCurrentA_ * 0.8f + sample.currentA * 0.2f;
    result.currentA = filteredCurrentA_;
    temperatureViolation_ = sample.temperatureC < config_.temperatureMin ||
                            sample.temperatureC > config_.temperatureMax;
    humidityViolation_ = sample.humidityPercent < config_.humidityMin ||
                         sample.humidityPercent > config_.humidityMax;
    currentViolation_ = sample.currentA > config_.currentMax;

    if (!doorInitialized_) {
        previousReedClosed_ = sample.reedClosed;
        lastDoorUpdateMs_ = nowMs;
        doorInitialized_ = true;
    } else if (sample.reedClosed != previousReedClosed_) {
        uint32_t elapsed = nowMs - lastDoorUpdateMs_;
        if (previousReedClosed_)
            doorClosedMs_ += elapsed;
        else
            doorOpenMs_ += elapsed;
        lastDoorUpdateMs_ = nowMs;
        previousReedClosed_ = sample.reedClosed;
        pendingEvent_ = sample.reedClosed ? ServiceEvent::DoorBecameClosed
                                          : ServiceEvent::DoorBecameOpen;
    } else {
        uint32_t elapsed = nowMs - lastDoorUpdateMs_;
        if (sample.reedClosed)
            doorClosedMs_ += elapsed;
        else
            doorOpenMs_ += elapsed;
        lastDoorUpdateMs_ = nowMs;
    }

    if (config_.telemetryIntervalMs > 0) {
        float hours = config_.telemetryIntervalMs / 3600000.0f;
        currentWh_ += filteredCurrentA_ * 12.0f * hours;
    }

    if (!networkAvailable && hasNetwork_) {
        pendingEvent_ = ServiceEvent::ConnectionLost;
        lostMeasurements_++;
        bufferedMeasurements_++;
    } else if (networkAvailable && !hasNetwork_) {
        pendingEvent_ = ServiceEvent::ConnectionRestored;
    } else if (networkAvailable) {
        bufferedMeasurements_ = 0;
    } else {
        lostMeasurements_++;
        bufferedMeasurements_++;
    }

    hasNetwork_ = networkAvailable;

    if (pendingEvent_ == ServiceEvent::None) {
        if (temperatureViolation_) pendingEvent_ = ServiceEvent::TemperatureOutOfRange;
        else if (humidityViolation_) pendingEvent_ = ServiceEvent::HumidityOutOfRange;
        else if (currentViolation_) pendingEvent_ = ServiceEvent::CurrentOutOfRange;
    }
    return result;
}

bool DeviceLogic::temperatureViolation() const { return temperatureViolation_; }
bool DeviceLogic::humidityViolation() const { return humidityViolation_; }
bool DeviceLogic::currentViolation() const { return currentViolation_; }
uint32_t DeviceLogic::doorOpenSeconds() const { return doorOpenMs_ / 1000; }
uint32_t DeviceLogic::doorClosedSeconds() const { return doorClosedMs_ / 1000; }
float DeviceLogic::consumptionWh() const { return currentWh_; }
uint32_t DeviceLogic::lostMeasurements() const { return lostMeasurements_; }
uint32_t DeviceLogic::bufferedMeasurements() const { return bufferedMeasurements_; }

ServiceEvent DeviceLogic::consumeEvent() {
    ServiceEvent event = pendingEvent_;
    pendingEvent_ = ServiceEvent::None;
    return event;
}
