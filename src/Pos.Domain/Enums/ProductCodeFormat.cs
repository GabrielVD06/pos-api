namespace Pos.Domain.Enums;

/// <summary>
/// Preferred product code symbology for labels and the camera viewfinder.
/// </summary>
public enum ProductCodeFormat
{
    /// <summary>1D barcodes (EAN, Code 128, etc.) — wide rectangular viewfinder.</summary>
    Barcode = 0,

    /// <summary>QR codes — square viewfinder.</summary>
    QrCode = 1,
}
