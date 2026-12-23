"""Planificatorul cu capacitate: debit pe stație, autobetoniere, pompe; verificare și alternative."""
from __future__ import annotations

import math
from collections import defaultdict
from datetime import date, datetime, timedelta

from schemas import (
    CapacityCheck,
    CapacityModel,
    DayPlan,
    LookaheadRequest,
    LookaheadResponse,
    OrderRef,
    Slot,
    SlotLoad,
    StationDay,
)

WEEKDAYS_RO = ["luni", "marți", "miercuri", "joi", "vineri", "sâmbătă", "duminică"]
DEFAULT_TIME = "08:00"


def _minutes(hhmm: str | None, default: str = DEFAULT_TIME) -> int:
    text = (hhmm or default).strip()
    try:
        h, m = text.split(":")[:2]
        return int(h) * 60 + int(m)
    except ValueError:
        h = "".join(ch for ch in text if ch.isdigit())[:2]
        return (int(h) if h else 8) * 60


def _hhmm(minutes: int) -> str:
    return f"{minutes // 60:02d}:{minutes % 60:02d}"


class Job:
    """O comandă pusă pe planșă: interval ocupat, debit, camioane, pompă."""

    def __init__(self, code: str, station: str, day: str, start: int, volume: float, pump: bool, cap: CapacityModel):
        self.code = code
        self.station = station
        self.day = day
        self.start = start
        rate = max(cap.pour_rate_m3_per_hour, 1.0)
        hours = max(volume / rate, 0.5) if volume > 0 else 0.5
        self.rate = volume / hours if hours > 0 else 0.0
        self.end = start + int(math.ceil(hours * 60))
        self.volume = volume
        self.pump = pump
        self.trucks = int(math.ceil(self.rate * (cap.truck_cycle_minutes / 60) / max(cap.truck_capacity_m3, 1))) if volume > 0 else 0

    def overlaps(self, a: int, b: int) -> bool:
        return self.start < b and self.end > a


class Schedule:
    def __init__(self, orders: list[OrderRef], capacity: CapacityModel, exclude_code: str | None = None):
        self.cap = capacity
        self.jobs: dict[str, list[Job]] = defaultdict(list)  # per zi
        for o in orders:
            if exclude_code and o.order_code == exclude_code:
                continue
            self.jobs[o.date].append(Job(o.order_code, o.station or self._default_station(), o.date,
                                         _minutes(o.time), o.volume, o.pump, capacity))

    def _default_station(self) -> str:
        return self.cap.stations[0].code if self.cap.stations else ""

    def station_capacity(self, station: str) -> float:
        for s in self.cap.stations:
            if s.code == station:
                return s.hourly_capacity_m3
        return self.cap.default_station_capacity_m3

    def stations(self) -> list[str]:
        return [s.code for s in self.cap.stations] or [""]

    def load(self, day: str, station: str, a: int, b: int) -> tuple[float, int, int, list[str]]:
        """Debitul însumat pe stație, pompele și camioanele folosite (global) în intervalul [a, b)."""
        rate = 0.0
        pumps = 0
        trucks = 0
        codes = []
        for j in self.jobs.get(day, []):
            if not j.overlaps(a, b):
                continue
            trucks += j.trucks
            if j.pump:
                pumps += 1
            if j.station == station:
                rate += j.rate
                codes.append(j.code)
        return rate, pumps, trucks, codes

    def check(self, day: str, time: str | None, station: str, volume: float, pump: bool) -> CapacityCheck:
        """Verifică dacă o comandă (nouă sau mutată) încape în interval, slot cu slot pe durata turnării."""
        station = station or self._default_station()
        job = Job("?", station, day, _minutes(time), volume, pump, self.cap)
        cap_m3 = self.station_capacity(station)
        worst = CapacityCheck(ok=True, station=station, capacity_m3=cap_m3, pump_count=self.cap.pump_count,
                              truck_count=self.cap.truck_count)
        problems = []
        step = max(self.cap.slot_minutes, 15)
        t = job.start
        while t < job.end:
            rate, pumps, trucks, _ = self.load(day, station, t, t + step)
            total_rate = rate + job.rate
            total_pumps = pumps + (1 if pump else 0)
            total_trucks = trucks + job.trucks
            if total_rate > worst.load_m3:
                worst.load_m3 = round(total_rate, 1)
            worst.pumps_used = max(worst.pumps_used, total_pumps)
            worst.trucks_used = max(worst.trucks_used, total_trucks)
            if total_rate > cap_m3 + 1e-6:
                problems.append(f"{_hhmm(t)}: {total_rate:.0f} mc/h față de {cap_m3:.0f} mc/h la stația {station or 'implicită'}")
            if total_pumps > self.cap.pump_count:
                problems.append(f"{_hhmm(t)}: {total_pumps} pompe față de {self.cap.pump_count} disponibile")
            if total_trucks > self.cap.truck_count:
                problems.append(f"{_hhmm(t)}: {total_trucks} autobetoniere față de {self.cap.truck_count}")
            t += step
        work_end = _minutes(self.cap.work_end, "18:00")
        work_start = _minutes(self.cap.work_start, "06:00")
        if job.start < work_start or job.end > work_end:
            problems.append(f"în afara programului {self.cap.work_start}–{self.cap.work_end}")
        if problems:
            worst.ok = False
            worst.detail = "; ".join(dict.fromkeys(problems))[:400]
        else:
            worst.detail = f"{worst.load_m3:.0f}/{cap_m3:.0f} mc/h, {worst.pumps_used}/{self.cap.pump_count} pompe, {worst.trucks_used}/{self.cap.truck_count} autobetoniere"
        return worst

    def alternatives(self, day: str, time: str | None, station: str, volume: float, pump: bool,
                     not_before: datetime | None = None) -> list[Slot]:
        """Cele mai apropiate intervale libere după momentul cerut: aceeași stație, apoi celelalte stații."""
        station = station or self._default_station()
        found: list[Slot] = []
        step = max(self.cap.slot_minutes, 30)
        work_start = _minutes(self.cap.work_start, "06:00")
        work_end = _minutes(self.cap.work_end, "18:00")
        start_day = datetime.strptime(day, "%Y-%m-%d").date()
        first_minute = _minutes(time)
        for offset in range(0, self.cap.search_days + 1):
            d = start_day + timedelta(days=offset)
            day_str = d.strftime("%Y-%m-%d")
            t = (first_minute + step) if offset == 0 else work_start
            t = max(t, work_start)
            # rotunjim la pasul grilei
            t = int(math.ceil(t / step) * step)
            while t < work_end:
                moment = datetime.combine(d, datetime.min.time()) + timedelta(minutes=t)
                if not_before is None or moment >= not_before:
                    for st in [station] + [s for s in self.stations() if s != station]:
                        if (day_str, _hhmm(t)) == (day, time) and st == station:
                            continue
                        check = self.check(day_str, _hhmm(t), st, volume, pump)
                        if check.ok:
                            note = "" if st == station else f"la stația {st}"
                            found.append(Slot(date=day_str, time=_hhmm(t), station=st, note=note))
                            break
                if len(found) >= self.cap.max_alternatives:
                    return found
                t += step
        return found


def lookahead(request: LookaheadRequest) -> LookaheadResponse:
    """Planul pe zile și stații: cât e încărcat fiecare interval, unde sunt conflictele."""
    started = datetime.now()
    cap = request.capacity
    schedule = Schedule(request.orders, cap)
    start = datetime.strptime(request.from_date, "%Y-%m-%d").date()
    step = max(cap.slot_minutes, 15)
    work_start = _minutes(cap.work_start, "06:00")
    work_end = _minutes(cap.work_end, "18:00")
    days: list[DayPlan] = []
    for offset in range(max(request.days, 1)):
        d: date = start + timedelta(days=offset)
        day_str = d.strftime("%Y-%m-%d")
        day_orders = [o for o in request.orders if o.date == day_str]
        stations: list[StationDay] = []
        max_pct = 0.0
        conflicts = 0
        for st in schedule.stations():
            cap_m3 = schedule.station_capacity(st)
            slots: list[SlotLoad] = []
            t = work_start
            while t < work_end:
                rate, pumps, trucks, codes = schedule.load(day_str, st, t, t + step)
                pct = rate / cap_m3 * 100 if cap_m3 else 0
                status = "depasit" if (rate > cap_m3 + 1e-6 or pumps > cap.pump_count or trucks > cap.truck_count) \
                    else "aproape" if pct >= 80 else "ok"
                if status == "depasit":
                    conflicts += 1
                max_pct = max(max_pct, pct)
                slots.append(SlotLoad(time=_hhmm(t), load_m3=round(rate, 1), capacity_m3=cap_m3, pumps_used=pumps,
                                      trucks_used=trucks, orders=codes, status=status))
                t += step
            stations.append(StationDay(station=st, capacity_m3=cap_m3, slots=slots))
        days.append(DayPlan(date=day_str, weekday=WEEKDAYS_RO[d.weekday()], orders=len(day_orders),
                            volume_m3=round(sum(o.volume for o in day_orders), 1), max_load_pct=round(max_pct, 0),
                            conflicts=conflicts, stations=stations))
    return LookaheadResponse(days=days, capacity=cap, latency_ms=int((datetime.now() - started).total_seconds() * 1000))
