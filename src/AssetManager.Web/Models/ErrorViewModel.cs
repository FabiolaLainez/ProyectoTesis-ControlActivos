namespace AssetManager.Web.Models;

public sealed class ErrorViewModel
{
    public string? RequestId { get; set; }

    public int? StatusCode { get; set; }

    public string? Mensaje { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
