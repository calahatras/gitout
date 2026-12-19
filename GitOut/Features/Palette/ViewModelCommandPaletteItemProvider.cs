using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows.Input;
using GitOut.Features.Input;

namespace GitOut.Features.Palette;

public sealed class ViewModelCommandPaletteItemProvider : IPaletteItemProvider
{
    private static readonly ConcurrentDictionary<
        Type,
        (PropertyInfo Property, PaletteCommandAttribute Attribute)[]
    > AnnotatedProperties = new();

    public IEnumerable<PaletteItem> GetItems(PaletteContext context) =>
        new[] { context.PageViewModel, context.ShellViewModel }
            .OfType<object>()
            .Distinct()
            .SelectMany(viewModel => CommandItems(viewModel, context));

    private static IEnumerable<PaletteItem> CommandItems(object viewModel, PaletteContext context)
    {
        foreach (
            (PropertyInfo property, PaletteCommandAttribute attribute) in GetAnnotated(
                viewModel.GetType()
            )
        )
        {
            if (
                attribute.Effect != CommandEffect.Safe
                || property.GetValue(viewModel) is not ICommand command
            )
            {
                continue;
            }

            var bindings = context
                .KeyBindings.Where(collected => ReferenceEquals(collected.Binding.Command, command))
                .ToList();
            KeyBinding? first = bindings.FirstOrDefault()?.Binding;
            var action = new PaletteAction(command, first?.CommandParameter, first?.CommandTarget);

            if (!CanExecute(action, context, property))
            {
                continue;
            }

            yield return PaletteItem.Run(
                attribute.Kind,
                attribute.Title,
                action,
                keywords: attribute.Keywords,
                shortcuts:
                [
                    .. bindings.Select(collected => KeyStroke.From(collected.Binding)).Distinct(),
                ]
            );
        }
    }

    private static bool CanExecute(
        PaletteAction action,
        PaletteContext context,
        PropertyInfo property
    )
    {
        try
        {
            return action.CanExecute(context.FocusTarget);
        }
        catch (InvalidCastException exception)
        {
            // A typed command (CallbackCommand<T>) was annotated but its parameter does not come
            // from a key binding. Leave it out rather than break the palette for every command.
            Trace.TraceWarning(
                "{0}.{1} is marked [PaletteCommand] but cannot run without a parameter: {2}",
                property.DeclaringType?.Name,
                property.Name,
                exception.Message
            );
            return false;
        }
    }

    private static (PropertyInfo Property, PaletteCommandAttribute Attribute)[] GetAnnotated(
        Type type
    ) =>
        AnnotatedProperties.GetOrAdd(type, static t =>
            [
                .. t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(property => typeof(ICommand).IsAssignableFrom(property.PropertyType))
                    .Select(property =>
                        (
                            property,
                            attribute: property.GetCustomAttribute<PaletteCommandAttribute>()
                        )
                    )
                    .Where(entry => entry.attribute is not null)
                    .Select(entry => (entry.property, entry.attribute!)),
            ]
        );
}
