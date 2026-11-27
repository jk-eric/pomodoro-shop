using System;
using System.Globalization;
using System.Windows.Forms;

internal static class Locale
{
    internal static bool English { get; private set; }
    internal static string Currency { get; private set; }

    static Locale() { Use("auto", RegionalCurrency); }

    internal static string RegionalCurrency {
        get { return RegionInfo.CurrentRegion.ISOCurrencySymbol == "CNY" ? "CNY" : "USD"; }
    }

    internal static void Use(string language, string currency)
    {
        English = language == "en" || (language != "zh" &&
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "zh");
        Currency = currency == "USD" ? "USD" : "CNY";
    }

    internal static string T(string chinese, string english) { return English ? english : chinese; }
    internal static string Symbol { get { return Currency == "USD" ? "$" : "¥"; } }
    internal static string UnitNote {
        get { return T("切换币种只更改金额单位，数值保持原样。", "Changing units keeps the same amounts."); }
    }
    internal const string SettingsTitle = "语言 / Language";
    internal static ComboBox LanguageBox(string code)
    {
        var box = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = SettingsTitle };
        box.Items.AddRange(new object[] { T("跟随系统", "System default"), "简体中文", "English" });
        box.SelectedIndex = code == "zh" ? 1 : code == "en" ? 2 : 0;
        return box;
    }
    internal static string LanguageCode(ComboBox box)
    {
        return box.SelectedIndex == 1 ? "zh" : box.SelectedIndex == 2 ? "en" : "auto";
    }
    internal static ComboBox CurrencyBox(string code)
    {
        var box = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = T("货币", "Currency") };
        box.Items.AddRange(new object[] { T("人民币 ¥ (CNY)", "CNY (¥)"), T("美元 $ (USD)", "USD ($)") });
        box.SelectedIndex = code == "USD" ? 1 : 0;
        return box;
    }
    internal static string CurrencyCode(ComboBox box) { return box.SelectedIndex == 1 ? "USD" : "CNY"; }
}
