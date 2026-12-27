namespace ClinicManagement.Domain.Enums;

public enum PaymentMethod
{
    Cash = 1,
    // Money already received outside the system (bank app, mobile wallet). No gateway is involved.
    ManualElectronic = 2
}
