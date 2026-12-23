export interface StationCapacityDto {
  code: string;
  hourlyCapacityM3: number;
}

// appsettings -> Planning
export interface CapacitySettingsDto {
  workStart: string;
  workEnd: string;
  slotMinutes: number;
  stations: StationCapacityDto[];
  defaultStationCapacityM3: number;
  truckCount: number;
  truckCapacityM3: number;
  truckCycleMinutes: number;
  pumpCount: number;
  pourRateM3PerHour: number;
  searchDays: number;
  maxAlternatives: number;
}

export interface SlotLoadDto {
  time: string;
  loadM3: number;
  capacityM3: number;
  pumpsUsed: number;
  trucksUsed: number;
  orders: string[];
  // ok | aproape | depasit
  status: string;
}

export interface StationDayDto {
  station: string;
  capacityM3: number;
  slots: SlotLoadDto[];
}

export interface DayPlanDto {
  date: string;
  weekday: string;
  orders: number;
  volumeM3: number;
  maxLoadPct: number;
  conflicts: number;
  stations: StationDayDto[];
}

export interface LookaheadDto {
  from: string;
  days: DayPlanDto[];
  capacity: CapacitySettingsDto;
  agentServiceOnline: boolean;
  error?: string;
  openOrders: number;
  negotiating: number;
}

export interface GetLookaheadInput {
  from?: string;
  days?: number;
}
