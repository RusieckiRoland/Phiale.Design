namespace Phiale.Design;

/// <summary>Primary input of a design scope. <see cref="Auto"/> behaves as <see cref="Classic"/> until the host reports touch as the primary input.</summary>
public enum DesignInteractionMode
{
    Classic = 0,
    Touch = 1,
    Auto = 2,
}
