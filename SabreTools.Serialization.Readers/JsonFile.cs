using System.IO;
using System.Text;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
#endif

namespace SabreTools.Serialization.Readers
{
    /// <summary>
    /// Base class for other JSON serializers
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public abstract class JsonFile<T> : BaseBinaryReader<T>
    {
        #region Serialization Context

#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
        /// <summary>
        /// Type info for the serializing type
        /// </summary>
        internal abstract JsonTypeInfo<T> GetTypeInfo();
#endif

        #endregion

        #region IByteReader

        /// <inheritdoc/>
        public override T? Deserialize(byte[]? data, int offset)
            => Deserialize(data, offset, new UTF8Encoding(false));

        /// <summary>
        /// Deserialize a byte array into <typeparamref name="T"/>
        /// </summary>
        /// <typeparam name="T">Type of object to deserialize to</typeparam>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <param name="encoding">Encoding to parse text as</param>
        /// <returns>Filled object on success, null on error</returns>
        public T? Deserialize(byte[]? data, int offset, Encoding encoding)
        {
            // If the data is invalid
            if (data is null || data.Length == 0)
                return default;

            // If the offset is out of bounds
            if (offset < 0 || offset >= data.Length)
                return default;

            // Create a memory stream and parse that
            var dataStream = new MemoryStream(data, offset, data.Length - offset);
            return Deserialize(dataStream, encoding);
        }

        #endregion

        #region IFileReader

        /// <inheritdoc/>
        public override T? Deserialize(string? path)
            => Deserialize(path, new UTF8Encoding(false));

        /// <summary>
        /// Deserialize a file into <typeparamref name="T"/>
        /// </summary>
        /// <typeparam name="T">Type of object to deserialize to</typeparam>
        /// <param name="path">Path to deserialize from</param>
        /// <param name="encoding">Encoding to parse text as</param>
        /// <returns>Filled object on success, null on error</returns>
        public T? Deserialize(string? path, Encoding encoding)
        {
            try
            {
                // If we don't have a file
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    return default;

                // Open the file for deserialization
                using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                return Deserialize(stream, encoding);
            }
            catch
            {
                // TODO: Handle logging the exception
                return default;
            }
        }

        #endregion

        #region IStreamReader

        /// <inheritdoc/>
        public override T? Deserialize(Stream? data)
            => Deserialize(data, new UTF8Encoding(false));

        /// <summary>
        /// Deserialize a Stream into <typeparamref name="T"/>
        /// </summary>
        /// <typeparam name="T">Type of object to deserialize to</typeparam>
        /// <param name="data">Stream to parse</param>
        /// <param name="encoding">Text encoding to use</param>
        /// <returns>Filled object on success, null on error</returns>
        public T? Deserialize(Stream? data, Encoding encoding)
        {
            // If the stream is invalid
            if (data is null || !data.CanRead)
                return default;

            try
            {
#if NET20 || NET35 || NET40 || NET452
                // Setup the serializer and the reader
                var serializer = JsonSerializer.Create();
                var streamReader = new StreamReader(data, encoding);
                var jsonReader = new JsonTextReader(streamReader);

                // Perform the deserialization and return
                return serializer.Deserialize<T>(jsonReader);
#else
                var finalStream = data;

#if NET5_0_OR_GREATER
                // Create a transcoding stream if not already UTF-8
                if (encoding.CodePage != Encoding.UTF8.CodePage)
                    finalStream = Encoding.CreateTranscodingStream(data, encoding, Encoding.UTF8);
#endif

                // TODO: Figure out how to transcode in earlier .NET versions
                var typeInfo = GetTypeInfo();
                return JsonSerializer.Deserialize(finalStream, typeInfo);
#endif
            }
            catch
            {
                // Ignore the actual error
                return default;
            }
        }

        #endregion
    }
}
