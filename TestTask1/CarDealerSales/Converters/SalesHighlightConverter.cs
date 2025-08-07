using System;
using System.Globalization;
using System.Windows.Data;

namespace CarDealerSales.Converters
{
    public class SalesHighlightConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double sales)
                return sales > 25000000;
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
} 