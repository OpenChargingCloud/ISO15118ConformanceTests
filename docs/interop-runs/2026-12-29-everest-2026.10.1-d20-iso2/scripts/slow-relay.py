#!/usr/bin/env python3
"""TCP relay that holds back every request of the car, so the station sees a car that takes its time.

  slow-relay.py <[addr%if]:port of the station> <listen port> <delay in ms>      plain TCP only
"""
import re, socket, sys, threading, time

host, port = re.fullmatch(r"\[(.+)\]:(\d+)", sys.argv[1]).groups()
listen, delay = int(sys.argv[2]), int(sys.argv[3]) / 1000


def pump(src, dst, wait):
    try:
        while data := src.recv(65536):
            time.sleep(wait)
            dst.sendall(data)
    except OSError:
        pass
    for s in (src, dst):
        try:
            s.shutdown(socket.SHUT_RDWR)
        except OSError:
            pass


srv = socket.socket(socket.AF_INET6, socket.SOCK_STREAM)
srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
srv.bind(("::", listen))
srv.listen(1)
print("listening", flush=True)
car, _ = srv.accept()
station = socket.create_connection((host, int(port)))
for s in (car, station):
    s.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
threading.Thread(target=pump, args=(station, car, 0), daemon=True).start()
pump(car, station, delay)
time.sleep(1)
