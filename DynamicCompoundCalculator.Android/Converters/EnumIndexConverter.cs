using System.Globalization;
using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.Android.Converters;

/// <summary>让 MAUI Picker 的索引与领域枚举进行双向绑定。</summary>
public sealed class EnumIndexConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Enum item ? System.Convert.ToInt32(item, culture) : -1;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var index = value is int number ? number : 0;
        return parameter?.ToString() switch
        {
            nameof(InterestRateType) => (InterestRateType)index,
            nameof(FundChangeType) => (FundChangeType)index,
            nameof(RecurrenceType) => (RecurrenceType)index,
            nameof(SpecialEventType) => (SpecialEventType)index,
            nameof(ChargeMethod) => (ChargeMethod)index,
            nameof(DayOfWeek) => (DayOfWeek)index,
            _ => Binding.DoNothing
        };
    }
}
