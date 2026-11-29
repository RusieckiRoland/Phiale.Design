using System;
using System.ComponentModel;
using System.Linq;
using Microsoft.UI.Xaml;
namespace Phiale.Design.WinUI;
/// <summary>Projects INotifyDataErrorInfo into declarative control states. Does not validate data.</summary>
public static class InputValidation
{
    public static readonly DependencyProperty SourceProperty = DependencyProperty.RegisterAttached("Source",typeof(object),typeof(InputValidation),new PropertyMetadata(null,Changed));
    public static readonly DependencyProperty PropertyNameProperty = DependencyProperty.RegisterAttached("PropertyName",typeof(string),typeof(InputValidation),new PropertyMetadata("",Changed));
    public static readonly DependencyProperty HasErrorProperty = DependencyProperty.RegisterAttached("HasError",typeof(bool),typeof(InputValidation),new PropertyMetadata(false,ErrorChanged));
    private static readonly DependencyProperty ObserverProperty = DependencyProperty.RegisterAttached("Observer",typeof(Observer),typeof(InputValidation),new PropertyMetadata(null));
    public static object GetSource(DependencyObject value) => value.GetValue(SourceProperty);
    public static void SetSource(DependencyObject value,object source) => value.SetValue(SourceProperty,source);
    public static string GetPropertyName(DependencyObject value) => (string)value.GetValue(PropertyNameProperty);
    public static void SetPropertyName(DependencyObject value,string name) => value.SetValue(PropertyNameProperty,name);
    public static bool GetHasError(DependencyObject value) => (bool)value.GetValue(HasErrorProperty);
    public static void SetHasError(DependencyObject value,bool hasError) => value.SetValue(HasErrorProperty,hasError);
    private static void ErrorChanged(DependencyObject value,DependencyPropertyChangedEventArgs args) => ApplyState(value);
    private static void ApplyState(DependencyObject value) { if(value is Microsoft.UI.Xaml.Controls.Control control) VisualStateManager.GoToState(control,GetHasError(value) ? "ValidationInvalid" : "ValidationValid",false); }
    private static void Changed(DependencyObject value,DependencyPropertyChangedEventArgs args)
    {
        if(value is not FrameworkElement target) return;
        if(target.GetValue(ObserverProperty) is not Observer observer) {
            observer=new Observer(target);target.SetValue(ObserverProperty,observer);
        }
        observer.Reconnect();
    }
    private sealed class Observer
    {
        private readonly FrameworkElement _target;
        private INotifyDataErrorInfo? _source;
        private bool _loaded;
        public Observer(FrameworkElement target) {
            _target=target; _loaded=target.IsLoaded || target.XamlRoot!=null;
            target.Loaded+=(_,_)=> { _loaded=true; Reconnect(); };
            target.Unloaded+=(_,_)=> { _loaded=false; Disconnect(); };
        }
        private void Disconnect() { if(_source!=null) _source.ErrorsChanged-=ErrorsChanged; _source=null; }
        public void Reconnect() {
            Disconnect();
            if(_loaded && GetSource(_target) is INotifyDataErrorInfo source) { _source=source; source.ErrorsChanged+=ErrorsChanged; }
            Refresh();
        }
        private void ErrorsChanged(object? sender,DataErrorsChangedEventArgs args) {
            if(string.IsNullOrEmpty(args.PropertyName)||args.PropertyName==GetPropertyName(_target)) {
                if(_target.DispatcherQueue.HasThreadAccess) Refresh(); else _target.DispatcherQueue.TryEnqueue(Refresh);
            }
        }
        private void Refresh() { _target.SetValue(HasErrorProperty,_source?.GetErrors(GetPropertyName(_target))?.Cast<object>().Any()==true); ApplyState(_target); }
    }
}



