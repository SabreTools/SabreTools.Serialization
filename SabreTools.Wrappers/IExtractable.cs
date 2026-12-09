namespace SabreTools.Wrappers
{
    /// <summary>
    /// Represents an item that is extractable
    /// </summary>
    /// TODO: Investigate whether it's possible to do an ExtractToStream
    /// TODO: For everything but .NET Framework 2.0 and 3.5, wire through a cancellation token
    public interface IExtractable
    {
        /// <summary>
        /// Extract to an output directory
        /// </summary>
        /// <param name="outputDirectory">Output directory to write to</param>
        /// <param name="includeDebug">True to include debug data, false otherwise</param>
        /// <returns>True if extraction succeeded, false otherwise</returns>
        public bool Extract(string outputDirectory, bool includeDebug);
    }
}
