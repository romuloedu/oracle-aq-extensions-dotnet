using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using Oracle.ManagedDataAccess.Types;
using System.Reflection;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging
{
    /// <summary>
    /// Implementação da interface IUdtMapper para mapeamento de payloads Oracle UDT para objetos C#.
    /// Fornece um método para mapear um payload UDT para um tipo de classe especificado.
    /// </summary>
    internal class UdtMapper : IUdtMapper
    {
        /// <summary>
        /// Mapeia o payload UDT fornecido para uma instância do tipo T.
        /// Este método usa reflexão para corresponder propriedades do payload UDT às propriedades do tipo de destino.
        /// </summary>
        /// <typeparam name="T">O tipo do objeto de destino.</typeparam>
        /// <param name="udtPayload">O payload UDT a ser mapeado.</param>
        /// <returns>Uma instância do tipo T populada com os valores mapeados.</returns>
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

        /// <summary>
        /// Mapeia o valor de uma propriedade com base no tipo de destino.
        /// </summary>
        /// <typeparam name="T">O tipo do objeto de destino.</typeparam>
        /// <param name="property">A propriedade de destino.</param>
        /// <param name="result">O objeto de destino.</param>
        /// <param name="udtPropertyValue">O valor da propriedade UDT.</param>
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

        /// <summary>
        /// Mapeia valores de data e hora do Oracle para tipos DateTime do .NET.
        /// </summary>
        /// <typeparam name="T">O tipo do objeto de destino.</typeparam>
        /// <param name="property">A propriedade de destino.</param>
        /// <param name="result">O objeto de destino.</param>
        /// <param name="udtPropertyValue">O valor da propriedade UDT Oracle.</param>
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

        /// <summary>
        /// Mapeia valores decimais do Oracle para tipos decimal do .NET.
        /// </summary>
        /// <typeparam name="T">O tipo do objeto de destino.</typeparam>
        /// <param name="property">A propriedade de destino.</param>
        /// <param name="result">O objeto de destino.</param>
        /// <param name="udtPropertyValue">O valor da propriedade UDT Oracle.</param>
        private static void MapDecimal<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (decimal?)null : oracleDecimal.Value);
            }
        }

        /// <summary>
        /// Mapeia valores numéricos do Oracle para tipos int do .NET.
        /// </summary>
        /// <typeparam name="T">O tipo do objeto de destino.</typeparam>
        /// <param name="property">A propriedade de destino.</param>
        /// <param name="result">O objeto de destino.</param>
        /// <param name="udtPropertyValue">O valor da propriedade UDT Oracle.</param>
        private static void MapInt<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (int?)null : Convert.ToInt32(oracleDecimal.Value));
            }
        }

        /// <summary>
        /// Mapeia valores numéricos do Oracle para tipos long do .NET.
        /// </summary>
        /// <typeparam name="T">O tipo do objeto de destino.</typeparam>
        /// <param name="property">A propriedade de destino.</param>
        /// <param name="result">O objeto de destino.</param>
        /// <param name="udtPropertyValue">O valor da propriedade UDT Oracle.</param>
        private static void MapLong<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (long?)null : Convert.ToInt64(oracleDecimal.Value));
            }
        }

        /// <summary>
        /// Mapeia valores numéricos do Oracle para tipos float do .NET.
        /// </summary>
        /// <typeparam name="T">O tipo do objeto de destino.</typeparam>
        /// <param name="property">A propriedade de destino.</param>
        /// <param name="result">O objeto de destino.</param>
        /// <param name="udtPropertyValue">O valor da propriedade UDT Oracle.</param>
        private static void MapFloat<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (float?)null : Convert.ToSingle(oracleDecimal.Value));
            }
        }

        /// <summary>
        /// Mapeia valores numéricos do Oracle para tipos double do .NET.
        /// </summary>
        /// <typeparam name="T">O tipo do objeto de destino.</typeparam>
        /// <param name="property">A propriedade de destino.</param>
        /// <param name="result">O objeto de destino.</param>
        /// <param name="udtPropertyValue">O valor da propriedade UDT Oracle.</param>
        private static void MapDouble<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleDecimal oracleDecimal)
            {
                property.SetValue(result, oracleDecimal.IsNull ? (double?)null : Convert.ToDouble(oracleDecimal.Value));
            }
        }

        /// <summary>
        /// Mapeia valores de texto do Oracle para tipos string do .NET.
        /// </summary>
        /// <typeparam name="T">O tipo do objeto de destino.</typeparam>
        /// <param name="property">A propriedade de destino.</param>
        /// <param name="result">O objeto de destino.</param>
        /// <param name="udtPropertyValue">O valor da propriedade UDT Oracle.</param>
        private static void MapString<T>(PropertyInfo property, T result, object udtPropertyValue) where T : class
        {
            if (udtPropertyValue is OracleString oracleString)
            {
                property.SetValue(result, oracleString.IsNull ? null : oracleString.Value);
            }
        }
    }
}