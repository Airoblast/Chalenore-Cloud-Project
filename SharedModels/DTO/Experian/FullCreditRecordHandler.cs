using System.Data.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedModels.DTO.Experian
{
    public static class DataReaderExtension
    {
        private static string ToFormattedString(object value)
        {
            if (value == null)
            {
                return null;
            }

            // Handle date formatting (adjust as necessary)
            if (value is DateTime dt)
            {
                // Use standard ISO format for consistency
                return dt.TimeOfDay == TimeSpan.Zero ? dt.ToString("yyyy-MM-dd") : dt.ToString("yyyy-MM-dd HH:mm:ss");
            }

            return value.ToString();
        }
        public static string ToNullableString(this DbDataReader reader, string columnName)

        {
            try
            {
                int ordinal = reader.GetOrdinal(columnName);
                if (reader.IsDBNull(ordinal))
                {
                    return null;
                }
                return ToFormattedString(reader.GetValue(ordinal));
            }
            catch (IndexOutOfRangeException)
            {
                // Handle cases where the column might not exist in the result set
                Console.WriteLine($"Warning: Column '{columnName}' not found in SqlDataReader.");
                return null;
            }
        }
    }
    
}
