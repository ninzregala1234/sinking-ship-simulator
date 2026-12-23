"""Passes the messages of a two-player battle between two devices on the home Wi-Fi. Nothing is stored and nothing goes on the internet.

usage: python -I battle_server.py 127.0.0.1 YOUR-PC-ADDRESS      (the addresses of this PC to listen on, port 8125)

One battle at a time. What the server says: R0 or R1 (you are the first or second player), J (the other one is there), L (the other one left), F (full).
What players say to each other is only a capital letter and numbers, so no name can ever be sent. Everything else is thrown away.
"""
import asyncio, base64, hashlib, ipaddress, re, sys, time

PORT, QUIET, FAST = 8125, 15, 150          # seconds without a word before a player is out; most messages a second
WORDS = re.compile(r"[HSWA][0-9,\-]{0,160}")
players = [None, None]
allowed = set()


class Player:
    def __init__(self, writer): self.w, self.heard, self.second, self.count = writer, time.monotonic(), 0, 0

    def say(self, text):
        if self.w.is_closing() or self.w.transport.get_write_buffer_size() > 65536: return
        b = text.encode(); n = len(b)
        self.w.write(bytes([0x81, n] if n < 126 else [0x81, 126, n >> 8, n & 255]) + b)


async def frame(r):
    """One message from a browser: (kind, text). Browsers always mask, and ours are short and whole."""
    a, b = await r.readexactly(2); n = b & 127
    if not a & 0x80 or not b & 0x80 or n == 127: raise ValueError("odd frame")
    if n == 126: n = int.from_bytes(await r.readexactly(2), "big")
    if n > 512: raise ValueError("too long")
    mask = await r.readexactly(4); d = await r.readexactly(n)
    return a & 15, bytes(c ^ mask[i & 3] for i, c in enumerate(d))


async def greet(r, w):
    head = (await r.readuntil(b"\r\n\r\n")).decode("latin-1").split("\r\n")
    h = {k.strip().lower(): v.strip() for k, _, v in (l.partition(":") for l in head[1:] if l)}
    origin = h.get("origin", ""); m = re.fullmatch(r"http://([0-9.]+|localhost)(:\d+)?", origin)
    ok = h.get("upgrade", "").lower() == "websocket" and "sec-websocket-key" in h and (not origin or m and m.group(1) in allowed)      # only pages from this PC; the game inside Unity sends no origin
    if not ok:
        w.write(b"HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"); return False
    key = base64.b64encode(hashlib.sha1((h["sec-websocket-key"] + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11").encode()).digest()).decode()
    w.write(f"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {key}\r\n\r\n".encode()); return True


async def serve(r, w):
    me = None
    try:
        if not ipaddress.ip_address(w.get_extra_info("peername")[0]).is_private: return
        if not await asyncio.wait_for(greet(r, w), 5): return
        p = Player(w)
        if None not in players: p.say("F"); await w.drain(); await asyncio.sleep(.5); return
        me = p; n = players.index(None); players[n] = me; me.say(f"R{n}"); print(time.strftime("%H:%M:%S"), "player", n + 1, "is here", flush=True)
        if None not in players: [q.say("J") for q in players]
        while True:
            kind, d = await asyncio.wait_for(frame(r), QUIET)
            if kind == 8: return
            if kind == 9: w.write(bytes([0x8a, min(len(d), 125)]) + d[:125]); continue
            if kind != 1: continue
            now = int(time.monotonic())
            if now != me.second: me.second, me.count = now, 0
            me.count += 1; text = d.decode("ascii", "replace"); other = players[1 - players.index(me)]
            if other and me.count <= FAST and WORDS.fullmatch(text): other.say(text)
    except (asyncio.TimeoutError, asyncio.IncompleteReadError, asyncio.LimitOverrunError, ConnectionError, ValueError, OSError): pass
    finally:
        if me in players and me:
            n = players.index(me); players[n] = None; print(time.strftime("%H:%M:%S"), "player", n + 1, "left", flush=True)
            if players[1 - n]:
                players[0], players[1] = players[1 - n], None; players[0].say("L"); players[0].say("R0")
        w.close()


class Here(asyncio.DatagramProtocol):
    """The Android app does not know the address of the PC: it asks the whole home Wi-Fi "SHIP?" and gets "SHIP!" back."""
    def connection_made(self, t): self.t = t
    def datagram_received(self, d, a):
        if d == b"SHIP?" and ipaddress.ip_address(a[0]).is_private: self.t.sendto(b"SHIP!", a)
    def error_received(self, e): pass


async def main():
    allowed.update(["localhost"] + sys.argv[1:]); up = []
    for a in sys.argv[1:] or ["127.0.0.1"]:
        if not ipaddress.ip_address(a).is_private: sys.exit(a + " is not a home address")
        try: up.append(await asyncio.start_server(serve, a, PORT, limit=8192)); print("listening on", a, PORT, flush=True)
        except OSError as e: print("cannot listen on", a, e, flush=True)
        try: await asyncio.get_running_loop().create_datagram_endpoint(Here, local_addr=(a, PORT))
        except OSError as e: print("the Android app cannot find", a, e, flush=True)
    if not up: sys.exit(1)
    await asyncio.gather(*(s.serve_forever() for s in up))

asyncio.run(main())
