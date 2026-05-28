using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace TfgVrEkman
{
    public static class MiniJson
    {
        public static string Serialize(object value)
        {
            var builder = new StringBuilder();
            SerializeValue(builder, value);
            return builder.ToString();
        }

        public static string Serialize(Dictionary<string, object> dictionary)
        {
            return Serialize((object)dictionary);
        }

        public static string SerializeVecSamples(List<Vec3Sample> samples)
        {
            return Serialize(samples);
        }

        public static string SerializeFloatDict(Dictionary<string, float> values)
        {
            return Serialize(values);
        }

        public static string SerializeTrial(TrialResult trial)
        {
            return Serialize(trial);
        }

        public static string WrapBulk(BulkResultsRequest bulk)
        {
            return Serialize(bulk);
        }

        private static void SerializeValue(StringBuilder builder, object value)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }

            if (value is string stringValue)
            {
                SerializeString(builder, stringValue);
                return;
            }

            if (value is bool boolValue)
            {
                builder.Append(boolValue ? "true" : "false");
                return;
            }

            if (value is Enum)
            {
                SerializeString(builder, value.ToString());
                return;
            }

            var valueType = value.GetType();
            if (IsNumeric(valueType))
            {
                builder.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }

            if (value is IDictionary dictionary)
            {
                SerializeDictionary(builder, dictionary);
                return;
            }

            if (value is IEnumerable enumerable)
            {
                SerializeEnumerable(builder, enumerable);
                return;
            }

            SerializeObject(builder, value);
        }

        private static void SerializeDictionary(StringBuilder builder, IDictionary dictionary)
        {
            builder.Append('{');
            var isFirst = true;
            foreach (DictionaryEntry entry in dictionary)
            {
                if (!isFirst)
                {
                    builder.Append(',');
                }

                isFirst = false;
                SerializeString(builder, Convert.ToString(entry.Key, CultureInfo.InvariantCulture));
                builder.Append(':');
                SerializeValue(builder, entry.Value);
            }

            builder.Append('}');
        }

        private static void SerializeEnumerable(StringBuilder builder, IEnumerable enumerable)
        {
            builder.Append('[');
            var isFirst = true;
            foreach (var item in enumerable)
            {
                if (!isFirst)
                {
                    builder.Append(',');
                }

                isFirst = false;
                SerializeValue(builder, item);
            }

            builder.Append(']');
        }

        private static void SerializeObject(StringBuilder builder, object value)
        {
            builder.Append('{');
            var isFirst = true;
            var fields = value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public);
            for (var i = 0; i < fields.Length; i++)
            {
                var field = fields[i];
                if (field.IsNotSerialized)
                {
                    continue;
                }

                if (!isFirst)
                {
                    builder.Append(',');
                }

                isFirst = false;
                SerializeString(builder, field.Name);
                builder.Append(':');
                SerializeValue(builder, field.GetValue(value));
            }

            builder.Append('}');
        }

        private static void SerializeString(StringBuilder builder, string value)
        {
            builder.Append('"');
            builder.Append(Escape(value ?? string.Empty));
            builder.Append('"');
        }

        private static bool IsNumeric(Type type)
        {
            var actualType = Nullable.GetUnderlyingType(type) ?? type;
            switch (Type.GetTypeCode(actualType))
            {
                case TypeCode.Byte:
                case TypeCode.SByte:
                case TypeCode.UInt16:
                case TypeCode.UInt32:
                case TypeCode.UInt64:
                case TypeCode.Int16:
                case TypeCode.Int32:
                case TypeCode.Int64:
                case TypeCode.Decimal:
                case TypeCode.Double:
                case TypeCode.Single:
                    return true;
                default:
                    return false;
            }
        }

        private static string Escape(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
        }
    }
}
