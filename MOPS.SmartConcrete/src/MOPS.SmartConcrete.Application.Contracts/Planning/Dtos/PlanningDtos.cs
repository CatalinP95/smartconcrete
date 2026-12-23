using System;
using System.Collections.Generic;

namespace MOPS.SmartConcrete.Planning.Dtos
{
    public class StationCapacityDto
    {
        public string Code { get; set; } = string.Empty;
        public decimal HourlyCapacityM3 { get; set; }
    }

    // din appsettings -> Planning
    public class CapacitySettingsDto
    {
        public string WorkStart { get; set; } = "06:00";
        public string WorkEnd { get; set; } = "18:00";
        public int SlotMinutes { get; set; } = 60;
        public List<StationCapacityDto> Stations { get; set; } = new();
        public decimal DefaultStationCapacityM3 { get; set; } = 40;
        public int TruckCount { get; set; } = 8;
        public decimal TruckCapacityM3 { get; set; } = 8;
        public int TruckCycleMinutes { get; set; } = 60;
        public int PumpCount { get; set; } = 2;
        public decimal PourRateM3PerHour { get; set; } = 20;
        public int SearchDays { get; set; } = 3;
        public int MaxAlternatives { get; set; } = 3;
    }

    public class SlotLoadDto
    {
        public string Time { get; set; } = string.Empty;
        public decimal LoadM3 { get; set; }
        public decimal CapacityM3 { get; set; }
        public int PumpsUsed { get; set; }
        public int TrucksUsed { get; set; }
        public List<string> Orders { get; set; } = new();
        public string Status { get; set; } = "ok";
    }

    public class StationDayDto
    {
        public string Station { get; set; } = string.Empty;
        public decimal CapacityM3 { get; set; }
        public List<SlotLoadDto> Slots { get; set; } = new();
    }

    public class DayPlanDto
    {
        public string Date { get; set; } = string.Empty;
        public string Weekday { get; set; } = string.Empty;
        public int Orders { get; set; }
        public decimal VolumeM3 { get; set; }
        public decimal MaxLoadPct { get; set; }
        public int Conflicts { get; set; }
        public List<StationDayDto> Stations { get; set; } = new();
    }

    public class LookaheadDto
    {
        public DateTime From { get; set; }
        public List<DayPlanDto> Days { get; set; } = new();
        public CapacitySettingsDto Capacity { get; set; } = new();
        public bool AgentServiceOnline { get; set; }
        public string? Error { get; set; }
        public int OpenOrders { get; set; }
        public int Negotiating { get; set; }
    }

    public class GetLookaheadInput
    {
        public DateTime? From { get; set; }
        public int Days { get; set; } = 7;
    }
}
