namespace SluggersLeague.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    /// <summary>The HTTP status being explained: 404 for a missing page, 500 for a crash.</summary>
    public int StatusCode { get; set; } = 500;

    public bool NotFound => StatusCode == 404;

    public bool ShowRequestId => !NotFound && !string.IsNullOrEmpty(RequestId);
}
