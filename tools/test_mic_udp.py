import socket
import time
import sys

# Configuration - adjust to match your appsettings.json
# Note: Based on current appsettings.json, port is 8080 and IP is 127.0.0.1
TARGET_IP = "127.0.0.1"
TARGET_PORT = 7251

def send_packet(message):
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        sock.sendto(message.encode('utf-8'), (TARGET_IP, TARGET_PORT))
        print(f"Sent: {message}")

if __name__ == "__main__":
    if len(sys.argv) < 2:
        print("Usage: python test_mic_udp.py <message> [delay_ms]")
        print("Example: python test_mic_udp.py LED1_ON 1000")
        sys.exit(1)

    msg = sys.argv[1]
    delay_ms = int(sys.argv[2]) if len(sys.argv) > 2 else 0

    if delay_ms > 0:
        time.sleep(delay_ms / 1000.0)

    send_packet(msg)
