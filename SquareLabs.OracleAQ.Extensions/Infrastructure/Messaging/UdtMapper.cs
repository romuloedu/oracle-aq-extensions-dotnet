using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using Oracle.ManagedDataAccess.Types;
using System.Reflection;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging
{
    /// <summary>
    /// Implementation of the IUdtMapper interface for mapping Oracle UDT payloads to C# objects.
    /// Provides a method to map a UDT payload to a specified class type.
    /// </summary>
    internal class UdtMapper : IUdtMapper
    {
        /// <summary>
        /// Maps the given UDT payload to an instance of type T.
        /// This method uses reflection to match properties from the UDT payload to the properties of the destination type.
        /// </summary>
        /// <typeparam name="T">The type of the destination object.</typeparam>
        /// <param name="udtPayload">The UDT payload to map.</param>
        /// <returns>An instance of type T populated with the mapped values.</returns>
        public T Map<T>(object udtPayload) where T : class, new()
        {
            var result = new T();
            var sourceType = udtPayload.GetType();

            var destinationProperties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite);

            foreach (var destProp in destinationProperties)
            {
                // Esta implementação simples assume que os nomes das propriedades são os mesmos
                // entre a classe de mapeamento UDT do usuário e o DTO final.
                var sourceProp = sourceType.GetProperty(destProp.Name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                if (sourceProp != null && sourceProp.CanRead)
                {
                    var value = sourceProp.GetValue(udtPayload);
                    destProp.SetValue(result, value);
                }
            }
            return result;
        }

        private static void MapPropertyValue<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            var type = property.PropertyType;

            if (type == typeof(DateTime) || type == typeof(DateTime?))
            {
                MapDateTime(property, result, udtPropertyValue);
            }
            else if (type == typeof(decimal) || type == typeof(decimal?))
            {
                MapDecimal(property, result, udtPropertyValue);
            }
            else if (type == typeof(int) || type == typeof(int?))
            {
                MapInt(property, result, udtPropertyValue);
            }
            else if (type == typeof(long) || type == typeof(long?))
            {
                MapLong(property, result, udtPropertyValue);
            }
            else if (type == typeof(float) || type == typeof(float?))
            {
                MapFloat(property, result, udtPropertyValue);
            }
            else if (type == typeof(double) || type == typeof(double?))
            {
                MapDouble(property, result, udtPropertyValue);
            }
            else if (type == typeof(string))
            {
                MapString(property, result, udtPropertyValue);
            }
        }

        private static void MapDateTime<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            switch (udtPropertyValue)
            {
                case OracleTimeStamp oracleTimeStamp:
                    property.SetValue(result, oracleTimeStamp.Value);
                    break;
                case OracleTimeStampTZ oracleTimeStampTZ:
                    property.SetValue(result, oracleTimeStampTZ.Value);
                    break;
                case OracleTimeStampLTZ oracleTimeStampLTZ:
                    property.SetValue(result, oracleTimeStampLTZ.Value);
                    break;
            }
        }

        private static void MapDecimal<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (decimal?)null : oracleDecimal.Value);
            }
        }

        private static void MapInt<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (int?)null : Convert.ToInt32(oracleDecimal.Value));
            }
        }

        private static void MapLong<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (long?)null : Convert.ToInt64(oracleDecimal.Value));
            }
        }

        private static void MapFloat<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (float?)null : Convert.ToSingle(oracleDecimal.Value));
            }
        }

        private static void MapDouble<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (double?)null : Convert.ToDouble(oracleDecimal.Value));
            }
        }

        private static void MapString<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleString oracleString)
            {
                property.SetValue(result, oracleString.IsNull ? null : oracleString.Value);
            }
        }
    }
}