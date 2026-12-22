import argparse
import json
import os
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone


DEFAULT_API_URL = "http://127.0.0.1:5080"
DEFAULT_DEVICE_ID = "9ba26015-dd88-4a1a-baed-fb563b89ea49"
DEFAULT_SENSORS = {
    "temperature": "36b896d1-6d27-465c-9c94-f0b0de7c0393",
    "humidity": "53f37a1e-d72c-4293-84c6-b5d10b7db200",
    "current": "b7c80347-cb5f-4d67-8fe9-029c278dc995",
}


def utc_now() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds").replace("+00:00", "Z")


def request_json(url: str, method: str, payload=None, token=None):
    body = None
    headers = {"Accept": "application/json"}
    if payload is not None:
        body = json.dumps(payload).encode("utf-8")
        headers["Content-Type"] = "application/json"
    if token:
        headers["Authorization"] = f"Bearer {token}"

    req = urllib.request.Request(url, data=body, headers=headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=10) as response:
            text = response.read().decode("utf-8")
            return response.status, json.loads(text) if text else {}
    except urllib.error.HTTPError as error:
        text = error.read().decode("utf-8")
        return error.code, text


def login(api_url: str, email: str, password: str) -> str:
    status, response = request_json(
        f"{api_url}/api/auth/login",
        "POST",
        {"email": email, "password": password},
    )
    if status != 200:
        raise RuntimeError(f"Login failed: HTTP {status}: {response}")
    token = response.get("accessToken")
    if not token:
        raise RuntimeError("Login response does not contain accessToken")
    return token


def post_reading(api_url: str, token: str, sensor_id: str, value: float,
                 unit: str, measured_at: str):
    payload = {
        "sensorId": sensor_id,
        "measuredAt": measured_at,
        "value": value,
        "unit": unit,
    }
    return request_json(
        f"{api_url}/api/telemetry-readings",
        "POST",
        payload,
        token,
    )


def post_state(api_url: str, token: str, device_id: str, event_type: str,
               state: str, occurred_at: str):
    payload = {
        "deviceId": device_id,
        "eventType": event_type,
        "occurredAt": occurred_at,
        "state": state,
    }
    return request_json(
        f"{api_url}/api/device-state-events",
        "POST",
        payload,
        token,
    )


def format_result(label: str, status, response):
    if isinstance(status, int) and status in (200, 201):
        print(f"[OK] {label}: HTTP {status}")
    else:
        print(f"[FAIL] {label}: HTTP {status}: {response}")


def parse_args():
    parser = argparse.ArgumentParser(
        description="Emulate ESP32 sensors and HTTPS API communication"
    )
    parser.add_argument("--api", default=os.getenv("CLINIC_API_URL", DEFAULT_API_URL))
    parser.add_argument("--email", default=os.getenv("CLINIC_DEVICE_EMAIL", "device@clinic.local"))
    parser.add_argument("--password", default=os.getenv("CLINIC_DEVICE_PASSWORD", ""))
    parser.add_argument("--device-id", default=DEFAULT_DEVICE_ID)
    parser.add_argument("--temperature", type=float, default=22.5)
    parser.add_argument("--humidity", type=float, default=45.0)
    parser.add_argument("--current", type=float, default=1.2)
    parser.add_argument("--reed-open", action="store_true")
    parser.add_argument("--offline", action="store_true",
                        help="Stop API communication and print buffered behavior")
    parser.add_argument("--loops", type=int, default=1)
    parser.add_argument("--interval", type=float, default=1.0)
    parser.add_argument("--temperature-sensor", default=DEFAULT_SENSORS["temperature"])
    parser.add_argument("--humidity-sensor", default=DEFAULT_SENSORS["humidity"])
    parser.add_argument("--current-sensor", default=DEFAULT_SENSORS["current"])
    return parser.parse_args()


def main():
    args = parse_args()
    if args.offline:
        print("[SIM] Network offline: measurements added to the virtual 20-record buffer")
        print("[SIM] Restore network by running the simulator without --offline")
        for index in range(args.loops):
            print(
                f"[SIM] Buffer {index + 1}: "
                f"T={args.temperature} C, H={args.humidity} %, I={args.current} A"
            )
            time.sleep(args.interval)
        return 0

    if not args.password:
        print("[ERROR] Set CLINIC_DEVICE_PASSWORD or pass --password", file=sys.stderr)
        return 2

    try:
        token = login(args.api, args.email, args.password)
    except Exception as error:
        print(f"[ERROR] {error}", file=sys.stderr)
        return 1

    print(f"[OK] ESP32 login via {args.api}")

    for index in range(args.loops):
        measured_at = utc_now()
        print(
            f"[SIM] Cycle {index + 1}: "
            f"Temperature={args.temperature} C, "
            f"Humidity={args.humidity} %, "
            f"Current={args.current} A, "
            f"Reed={'Open' if args.reed_open else 'Closed'}"
        )

        status, response = post_reading(
            args.api, token, args.temperature_sensor,
            args.temperature, "C", measured_at,
        )
        format_result("temperature telemetry", status, response)

        status, response = post_reading(
            args.api, token, args.humidity_sensor,
            args.humidity, "Percent", measured_at,
        )
        format_result("humidity telemetry", status, response)

        status, response = post_reading(
            args.api, token, args.current_sensor,
            args.current, "A", measured_at,
        )
        format_result("current telemetry", status, response)

        state = "Maintenance" if (
            args.temperature > 26 or args.temperature < 18 or
            args.humidity > 70 or args.humidity < 30 or
            args.current > 2.5
        ) else "Online"
        status, response = post_state(
            args.api,
            token,
            args.device_id,
            "ReedOpen" if args.reed_open else "ReedClosed",
            state,
            measured_at,
        )
        format_result("device state", status, response)

        if index + 1 < args.loops:
            time.sleep(args.interval)

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
