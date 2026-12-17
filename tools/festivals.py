#!/usr/bin/env python3
"""
Works out when the Hindu festivals are (they follow the moon), in India's time, for tools/seasons.py.
Checked against published calendars: the same day, or a day off where calendars themselves disagree.

    pip install ephem; python3 tools/festivals.py      # prints a few years
"""
import datetime as D
import math
import ephem

IST = 5.5 / 24

def lon(body, t):
    b = body(); b.compute(t, epoch=t)
    return math.degrees(float(ephem.Ecliptic(b, epoch=t).lon)) % 360

def sign(t):        # the sun's place among the stars (Lahiri), 0 = Mesha
    return int(((lon(ephem.Sun, t) - 23.85 - (float(t) - float(ephem.Date("2000/1/1"))) / 365.25 * 50.29 / 3600) % 360) // 30)

def tithi(t):       # the moon's day, 1..30 (15 full, 30 new)
    return int(((lon(ephem.Moon, t) - lon(ephem.Sun, t)) % 360) // 12) + 1

def months(y):      # (new moon, the next one, month: 1 = Chaitra), leap months left out
    nm, out = ephem.next_new_moon(ephem.Date(f"{y - 1}/12/1")), []
    while nm < ephem.Date(f"{y + 1}/1/20"):
        nx = ephem.next_new_moon(ephem.Date(nm + 1))
        if sign(nm) != sign(nx): out.append((nm, nx, (sign(nm) + 1) % 12 + 1))
        nm = nx
    return out

def find(y, month, want, hour):
    """The day on which moon day `want` is running at `hour` in India (or, if none, the day it starts)."""
    for nm, nx, m in months(y):
        if m != month: continue
        first, hits = ephem.Date(nm + IST).datetime().date(), []
        for hours in ([hour], range(24)):
            for k in range(0 if want < 25 else 20, 32):
                d = first + D.timedelta(k)
                for h in hours:
                    t = ephem.Date(ephem.Date(D.datetime.combine(d, D.time())) + h / 24 - IST)
                    if nm - 0.6 < t < nx + 0.6 and tithi(t) == want: hits.append(d); break
            if hits: break
        for d in hits:
            if d.year == y: return d

def year(y):
    return {"shivaratri": find(y, 11, 29, 24.2), "holi": find(y, 12, 15, 18.5) + D.timedelta(1), "rakhi": find(y, 5, 15, 8), "janmashtami": find(y, 5, 23, 24.1),
            "ganesh": find(y, 6, 4, 12), "dussehra": find(y, 7, 10, 14.3), "karva": find(y, 7, 19, 20.3), "diwali": find(y, 7, 30, 18.7)}

if __name__ == "__main__":
    for y in range(2026, 2033): print(y, {k: v.strftime("%m-%d") for k, v in year(y).items()})
