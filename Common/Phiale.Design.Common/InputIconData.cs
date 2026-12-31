namespace Phiale.Design;

/// <summary>Shared 16 DIP input glyph paths.</summary>
public static class InputIconData
{
    public const string Restore = "M6,3 L2.5,6.5 L6,10 M2.5,6.5 H9 A3.5,3.5 0 0 1 9,13.5 H7";
    public const string Clear = "M4,4 L12,12 M12,4 L4,12";
    public const string Lock = "M4.5,7.2 H11.5 V13 H4.5 Z M6,7.2 V5.4 A2,2 0 0 1 10,5.4 V7.2";
    public const string Error = "M8,1.9 A6.1,6.1 0 1 0 8.01,1.9 Z M8,4.9 V8.6 M8,10.9 V11.1";
    public const string Warning = "M8,2.4 L14.2,13.2 H1.8 Z M8,6.4 V9.4 M8,11.3 V11.5";
    public const string Info = "M8,1.9 A6.1,6.1 0 1 0 8.01,1.9 Z M8,7.3 V11.4 M8,4.9 V5.1";
    public const string Success = "M8,1.9 A6.1,6.1 0 1 0 8.01,1.9 Z M4.5,8 L7,10.5 L11.5,5.5";
    public const string Loading = "M8,2 A6,6 0 1 1 2,8";
    /// <summary>Six filled dots in the shared 16 DIP input glyph box.</summary>
    public const string DragGrip =
        "M5,4 A1,1 0 1 1 7,4 A1,1 0 1 1 5,4 Z M9,4 A1,1 0 1 1 11,4 A1,1 0 1 1 9,4 Z " +
        "M5,8 A1,1 0 1 1 7,8 A1,1 0 1 1 5,8 Z M9,8 A1,1 0 1 1 11,8 A1,1 0 1 1 9,8 Z " +
        "M5,12 A1,1 0 1 1 7,12 A1,1 0 1 1 5,12 Z M9,12 A1,1 0 1 1 11,12 A1,1 0 1 1 9,12 Z";

    public const double Size = 16;
    public const double StrokeThickness = 1.4;
}
