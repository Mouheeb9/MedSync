using System.Net.Http.Headers;
using MedSync.Contracts.Appointments;
using MedSync.Contracts.Doctors;
using MedSync.Contracts.Patients;
using MedSync.Contracts.Slots;

namespace MedSync.BlazorApp.Services;

public class ApiService
{
    private readonly HttpClient _http;
    private readonly TokenProvider _token;

    public ApiService(HttpClient http, TokenProvider token)
    {
        _http = http;
        _token = token;
    }

    private void Auth() =>
        _http.DefaultRequestHeaders.Authorization = _token.AccessToken is null
            ? null
            : new AuthenticationHeaderValue("Bearer", _token.AccessToken);

    // ── Doctors ──────────────────────────────────────────────────────────────
    public async Task<List<DoctorResponse>> GetDoctorsAsync()
    {
        Auth();
        return await _http.GetFromJsonAsync<List<DoctorResponse>>("/api/v1/doctors") ?? [];
    }

    public async Task<DoctorResponse?> CreateDoctorAsync(CreateDoctorRequest req)
    {
        Auth();
        var res = await _http.PostAsJsonAsync("/api/v1/doctors", req);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<DoctorResponse>();
    }

    public async Task DeleteDoctorAsync(Guid id)
    {
        Auth();
        (await _http.DeleteAsync($"/api/v1/doctors/{id}")).EnsureSuccessStatusCode();
    }

    // ── Patients ─────────────────────────────────────────────────────────────
    public async Task<List<PatientResponse>> GetPatientsAsync()
    {
        Auth();
        return await _http.GetFromJsonAsync<List<PatientResponse>>("/api/v1/patients") ?? [];
    }

    public async Task<PatientResponse?> CreatePatientAsync(CreatePatientRequest req)
    {
        Auth();
        var res = await _http.PostAsJsonAsync("/api/v1/patients", req);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<PatientResponse>();
    }

    public async Task DeletePatientAsync(Guid id)
    {
        Auth();
        (await _http.DeleteAsync($"/api/v1/patients/{id}")).EnsureSuccessStatusCode();
    }

    // ── Slots ─────────────────────────────────────────────────────────────────
    public async Task<List<SlotResponse>> GetAvailableSlotsAsync(Guid? doctorId = null, DateOnly? date = null)
    {
        Auth();
        var qs = new List<string>();
        if (doctorId.HasValue) qs.Add($"doctorId={doctorId}");
        if (date.HasValue) qs.Add($"date={date:yyyy-MM-dd}");
        var url = "/api/v1/slots/available" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");
        return await _http.GetFromJsonAsync<List<SlotResponse>>(url) ?? [];
    }

    public async Task<SlotResponse?> CreateSlotAsync(CreateSlotRequest req)
    {
        Auth();
        var res = await _http.PostAsJsonAsync("/api/v1/slots", req);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<SlotResponse>();
    }

    public async Task DeleteSlotAsync(Guid id)
    {
        Auth();
        (await _http.DeleteAsync($"/api/v1/slots/{id}")).EnsureSuccessStatusCode();
    }

    // ── Appointments ──────────────────────────────────────────────────────────
    public async Task<List<AppointmentResponse>> GetAppointmentsAsync()
    {
        Auth();
        return await _http.GetFromJsonAsync<List<AppointmentResponse>>("/api/v1/appointments") ?? [];
    }

    public async Task<AppointmentResponse?> BookAppointmentAsync(BookAppointmentRequest req)
    {
        Auth();
        var res = await _http.PostAsJsonAsync("/api/v1/appointments", req);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<AppointmentResponse>();
    }

    public async Task CancelAppointmentAsync(Guid id)
    {
        Auth();
        (await _http.DeleteAsync($"/api/v1/appointments/{id}")).EnsureSuccessStatusCode();
    }
}
