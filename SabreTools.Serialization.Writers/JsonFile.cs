using System.IO;
using System.Text;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
#endif
using SabreTools.IO.Extensions;

namespace SabreTools.Serialization.Writers
{
    /// <summary>
    /// Base class for other JSON serializers
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public abstract class JsonFile<T> : BaseBinaryWriter<T>
    {
        #region Serialization Context

#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
        /// <summary>
        /// Type info for the serializing type
        /// </summary>
        internal abstract JsonTypeInfo<T> GetTypeInfo();
#endif

        #endregion

        #region IByteWriter

        /// <inheritdoc/>
        public override byte[]? SerializeArray(T? obj)
            => SerializeArray(obj, new UTF8Encoding(false));

        /// <summary>
        /// Serialize a <typeparamref name="T"/> into a byte array
        /// </summary>
        /// <typeparam name="T">Type of object to serialize from</typeparam>
        /// <param name="obj">Data to serialize</param>
        /// <param name="encoding">Encoding to parse text as</param>
        /// <returns>Filled object on success, null on error</returns>
        public byte[]? SerializeArray(T? obj, Encoding encoding)
        {
            using var stream = Serialize(obj, encoding);
            if (stream is null)
                return null;

            byte[] bytes = new byte[stream.Length];
            int read = stream.Read(bytes, 0, bytes.Length);
            return bytes;
        }

        #endregion

        #region IFileWriter

        /// <inheritdoc/>
        public override bool SerializeFile(T? obj, string? path)
            => Serialize(obj, path, new UTF8Encoding(false));

        /// <summary>
        /// Serialize a <typeparamref name="T"/> into a file
        /// </summary>
        /// <typeparam name="T">Type of object to serialize from</typeparam>
        /// <param name="obj">Data to serialize</param>
        /// <param name="path">Path to the file to serialize to</param>
        /// <param name="encoding">Encoding to parse text as</param>
        /// <returns>True on successful serialization, false otherwise</returns>
        public bool Serialize(T? obj, string? path, Encoding encoding)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            using var stream = Serialize(obj, encoding);
            if (stream is null)
                return false;

            using var fs = File.Open(path, FileMode.Create, FileAccess.Write, FileShare.None);
            stream.BlockCopy(fs);
            fs.Flush();

            return true;
        }

        #endregion

        #region IStreamWriter

        /// <inheritdoc/>
        public override Stream? SerializeStream(T? obj)
            => Serialize(obj, new UTF8Encoding(false));

        /// <summary>
        /// Serialize a <typeparamref name="T"/> into a Stream
        /// </summary>
        /// <typeparam name="T">Type of object to serialize from</typeparam>
        /// <param name="obj">Data to serialize</param>
        /// <param name="encoding"></param>
        /// <returns>Filled object on success, null on error</returns>
        public Stream? Serialize(T? obj, Encoding encoding)
        {
            // If the object is null
            if (obj is null)
                return null;

#if NET20 || NET35 || NET40 || NET452
            // Setup the serializer and the writer
            var serializer = JsonSerializer.Create();
            var stream = new MemoryStream();
            var streamWriter = new StreamWriter(stream, encoding);
            var jsonWriter = new JsonTextWriter(streamWriter);

            // Perform the deserialization
            serializer.Serialize(jsonWriter, obj);

            // Seek back to the beginning and return
            stream.SeekIfPossible(0, SeekOrigin.Begin);
            return stream;
#else
            // Perform the deserialization
            var stream = new MemoryStream();
            var typeInfo = GetTypeInfo();
            JsonSerializer.Serialize(stream, obj, typeInfo);

            // Seek back to the beginning of the stream
            stream.SeekIfPossible(0, SeekOrigin.Begin);

#if NET5_0_OR_GREATER
            // If the expected encoding is UTF-8, return
            if (encoding.CodePage == Encoding.UTF8.CodePage)
                return stream;

            // Create and return a transcoding stream
            var transcodingStream = Encoding.CreateTranscodingStream(stream, Encoding.UTF8, encoding);
            return transcodingStream;
#else
            // Return the stream without transcoding
            // TODO: Figure out how to transcode in earlier .NET versions
            return stream;
#endif
#endif
        }

        #endregion
    }
}
