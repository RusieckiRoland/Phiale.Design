using System;
using System.Windows;
using System.Windows.Controls;

namespace Phiale.Design.Wpf;

/// <summary>Application-wide opt-in for color emoji in registered native WPF editors.</summary>
public static class WpfEmojiRendering
{
    private static readonly object ResourceKey = new();
    private sealed class Session
    {
        private Lazy<EmojiArtwork?>? artwork = new(EmojiArtwork.Load);
        internal EmojiArtwork? GetArtwork() => artwork?.Value;
        internal void Release() => artwork = null;
    }
    private static readonly DependencyProperty SessionProperty = DependencyProperty.RegisterAttached(
        "Session", typeof(Session), typeof(WpfEmojiRendering), new PropertyMetadata(null, SessionChanged));
    private static readonly DependencyProperty EditorStateProperty = DependencyProperty.RegisterAttached(
        "EditorState", typeof(EmojiEditor), typeof(WpfEmojiRendering));

    public static bool ColorEmojiEnabled
    {
        get => Application.Current?.Resources[ResourceKey] is Session;
        set
        {
            var application = Application.Current ?? throw new InvalidOperationException("Create the WPF Application before configuring emoji.");
            application.Dispatcher.VerifyAccess();
            if (value == ColorEmojiEnabled) return;
            if (value) application.Resources[ResourceKey] = new Session();
            else if (application.Resources[ResourceKey] is Session previous)
            {
                previous.Release();
                application.Resources.Remove(ResourceKey);
            }
        }
    }

    /// <summary>Opt a template part into the application setting. Does not start rendering by itself.</summary>
    public static void RegisterEditor(TextBox editor) => editor.SetResourceReference(SessionProperty, ResourceKey);

    /// <summary>Release a template part before it is replaced.</summary>
    public static void UnregisterEditor(TextBox editor) => editor.ClearValue(SessionProperty);

    private static void SessionChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        var editor = (TextBox)target;
        if (editor.GetValue(EditorStateProperty) is EmojiEditor old)
        {
            old.Dispose();
            editor.ClearValue(EditorStateProperty);
        }
        if (args.NewValue is Session session)
            editor.SetValue(EditorStateProperty, new EmojiEditor(editor, session.GetArtwork));
    }
}
