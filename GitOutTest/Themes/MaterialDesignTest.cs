using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using NUnit.Framework;

namespace GitOut.Themes;

[Apartment(ApartmentState.STA)]
public class MaterialDesignTest
{
    [TestCase("MaterialCheckBoxStyle", typeof(CheckBox))]
    [TestCase("MaterialRadioButtonStyle", typeof(RadioButton))]
    [TestCase("MaterialFormAreaStyle", typeof(TextBox))]
    [TestCase("MaterialButtonStyle", typeof(Button))]
    public void StyleShouldSupportDisabledState(string styleKey, Type controlType)
    {
        // registers the "pack" uri scheme, which Application otherwise does
        _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
        var theme = new ResourceDictionary
        {
            Source = new Uri(
                "/GitOut;component/Themes/Material/MaterialDesign.xaml",
                UriKind.Relative
            ),
        };
        var control = (Control)Activator.CreateInstance(controlType)!;
        control.Resources = theme;
        control.Style = (Style)theme[styleKey];
        Assert.That(control.ApplyTemplate(), Is.True);

        Assert.That(() => control.IsEnabled = false, Throws.Nothing);
    }
}
