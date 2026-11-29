namespace JetX.BackOffice.Models;

public class JetTelemetryDto
{
    public string matricula { get; set; } = string.Empty;
    public string modelo { get; set; } = string.Empty;
    public string estado { get; set; } = string.Empty;
    public double latitud { get; set; }
    public double longitud { get; set; }
    public int altitudPies { get; set; }
    public int rumbo { get; set; }
    public int velocidad { get; set; }
    public bool esJetX { get; set; }
}