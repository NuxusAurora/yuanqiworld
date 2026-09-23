"""Bridge OpenSSH ProxyCommand over a local HTTP CONNECT proxy.

Usage: python -u ssh_http_connect.py PROXY_HOST PROXY_PORT SSH_HOST SSH_PORT
"""

import os
import re
import socket
import sys
import threading


def _copy_stdin(connection):
    try:
        while data := os.read(sys.stdin.fileno(), 65536):
            connection.sendall(data)
        connection.shutdown(socket.SHUT_WR)
    except (OSError, ValueError):
        pass


def _write_stdout(data):
    while data:
        data = data[os.write(sys.stdout.fileno(), data) :]


def main():
    if len(sys.argv) != 5:
        raise ValueError("expected PROXY_HOST PROXY_PORT SSH_HOST SSH_PORT")

    proxy_host, proxy_port_text, ssh_host, ssh_port_text = sys.argv[1:]
    proxy_port = int(proxy_port_text)
    ssh_port = int(ssh_port_text)
    if not re.fullmatch(r"[A-Za-z0-9.-]+", ssh_host):
        raise ValueError("invalid SSH host")
    if not all(1 <= port <= 65535 for port in (proxy_port, ssh_port)):
        raise ValueError("invalid port")

    with socket.create_connection((proxy_host, proxy_port), timeout=10) as connection:
        address = f"{ssh_host}:{ssh_port}"
        request = f"CONNECT {address} HTTP/1.1\r\nHost: {address}\r\n\r\n"
        connection.sendall(request.encode("ascii"))

        response = bytearray()
        while b"\r\n\r\n" not in response:
            chunk = connection.recv(4096)
            if not chunk:
                raise ConnectionError("proxy closed before CONNECT response")
            response.extend(chunk)
            if len(response) > 16384:
                raise ConnectionError("proxy response headers too large")

        headers, pending = response.split(b"\r\n\r\n", 1)
        status = headers.split(b"\r\n", 1)[0]
        if not re.fullmatch(rb"HTTP/1\.[01] 200(?: .*)?", status):
            raise ConnectionError(f"proxy CONNECT failed: {status.decode('ascii', 'replace')}")

        connection.settimeout(None)
        if pending:
            _write_stdout(pending)
        threading.Thread(target=_copy_stdin, args=(connection,), daemon=True).start()
        while data := connection.recv(65536):
            _write_stdout(data)


if __name__ == "__main__":
    try:
        main()
    except (ConnectionError, OSError, ValueError) as error:
        print(f"SSH proxy: {error}", file=sys.stderr)
        sys.exit(1)
