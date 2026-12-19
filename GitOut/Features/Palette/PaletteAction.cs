using System.Windows;
using System.Windows.Input;

namespace GitOut.Features.Palette;

public sealed record PaletteAction(
    ICommand Command,
    object? Parameter = null,
    IInputElement? Target = null
)
{
    public bool CanExecute(IInputElement? fallbackTarget = null) =>
        Command switch
        {
            RoutedCommand routed => routed.CanExecute(Parameter, Target ?? fallbackTarget),
            _ => Command.CanExecute(Parameter),
        };

    public void Execute(IInputElement? fallbackTarget = null)
    {
        switch (Command)
        {
            case RoutedCommand routed:
                routed.Execute(Parameter, Target ?? fallbackTarget);
                break;
            default:
                Command.Execute(Parameter);
                break;
        }
    }
}
