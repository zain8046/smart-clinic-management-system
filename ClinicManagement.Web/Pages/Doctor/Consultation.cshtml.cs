using ClinicManagement.Web.Models;
using ClinicManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.Web.Pages.Doctor;

public class ConsultationModel(PatientApiClient api) : ClinicPage(api)
{
    private const int MedicineRows = 1;

    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public ConsultationInput Input { get; set; } = new();
    public ConsultationVm? Consultation { get; private set; }
    public List<HistoryItemVm> History { get; private set; } = new();
    public bool ReadOnly => Consultation?.Status == "Completed";

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await LoadAsync()) return Page();
        var c = Consultation!;
        Input = new ConsultationInput
        {
            Complaint = c.Complaint, Findings = c.Findings, Diagnosis = c.Diagnosis, Notes = c.Notes,
            Medicines = c.Medicines.ToList(), RowVersion = c.RowVersion
        };
        PadMedicines();
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!ModelState.IsValid) { await ReloadForEditAsync(); return Page(); }
        var r = await SaveCoreAsync();
        if (r.Success) { TempData["Flash"] = r.Message; return RedirectToPage(new { id = Id }); }
        ShowErrors(r);
        await ReloadForEditAsync();
        return Page();
    }

    // "Complete" first saves what is on screen, then asks the server to complete and bill.
    public async Task<IActionResult> OnPostCompleteAsync()
    {
        if (!ModelState.IsValid) { await ReloadForEditAsync(); return Page(); }
        var save = await SaveCoreAsync();
        if (!save.Success) { ShowErrors(save); await ReloadForEditAsync(); return Page(); }

        var done = await Api.SendAsync<CompleteResultVm>(HttpMethod.Post, $"api/consultations/{Id}/complete", new { save.Data!.RowVersion });
        if (done.Success)
        {
            TempData["Flash"] = done.Data is { InvoiceStatus: "Paid" }
                ? "Consultation completed. No payment required."
                : "Consultation completed. The invoice was sent to reception.";
            return RedirectToPage("Prescription", new { id = Id });
        }
        ShowErrors(done);
        await ReloadForEditAsync();
        // The draft WAS saved, so use its new version; otherwise the next save would look stale.
        ModelState.Remove("Input.RowVersion");
        Input.RowVersion = save.Data!.RowVersion;
        return Page();
    }

    private Task<ApiResponse<ConsultationVm>> SaveCoreAsync() =>
        Api.SendAsync<ConsultationVm>(HttpMethod.Put, $"api/consultations/{Id}", new
        {
            Input.Complaint, Input.Findings, Input.Diagnosis, Input.Notes,
            // rows left blank on screen are simply not medicines
            Medicines = Input.Medicines.Where(m => !string.IsNullOrWhiteSpace(m.MedicineName)
                || !string.IsNullOrWhiteSpace(m.Dose) || !string.IsNullOrWhiteSpace(m.Frequency) || !string.IsNullOrWhiteSpace(m.Duration) || !string.IsNullOrWhiteSpace(m.Instructions))
                .Select(m => new { m.MedicineName, m.Dose, m.Frequency, m.Duration, m.Instructions }),
            Input.RowVersion
        });

    private async Task<bool> LoadAsync()
    {
        var c = await Api.SendAsync<ConsultationVm>(HttpMethod.Get, $"api/consultations/{Id}");
        if (!c.Success || c.Data is null) { ShowErrors(c); return false; }
        Consultation = c.Data;
        var h = await Api.SendAsync<List<HistoryItemVm>>(HttpMethod.Get, $"api/consultations/{Id}/history");
        if (h.Success && h.Data is not null) History = h.Data;
        else ShowErrors(h);
        return true;
    }

    // After a failed save keep what the doctor typed (including a stale RowVersion, so a conflict stays a conflict).
    private async Task ReloadForEditAsync() { await LoadAsync(); PadMedicines(); }

    private void PadMedicines()
    {
        while (Input.Medicines.Count < MedicineRows) Input.Medicines.Add(new MedicineVm());
    }
}
