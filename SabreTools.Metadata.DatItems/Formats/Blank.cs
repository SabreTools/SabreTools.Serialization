using System.Xml.Serialization;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#endif

namespace SabreTools.Metadata.DatItems.Formats
{
    /// <summary>
    /// Represents a blank set from an input DAT
    /// </summary>
#if NET20 || NET35 || NET40 || NET452
    [JsonObject("blank")]
#endif
    [XmlRoot("blank")]
    public sealed class Blank : DatItem<Data.Models.Metadata.Blank>
    {
        #region Properties

        /// <inheritdoc>/>
        public override Data.Models.Metadata.ItemType ItemType
            => Data.Models.Metadata.ItemType.Blank;

        #endregion

        #region Constructors

        public Blank() : base() { }

        public Blank(Data.Models.Metadata.Blank item) : base(item) { }

        public Blank(Data.Models.Metadata.Blank item, Machine machine, Source source) : this(item)
        {
            Source = source;
            CopyMachineInformation(machine);
        }

        public Blank(Data.Models.Metadata.Blank item, long machineIndex, long sourceIndex) : this(item)
        {
            SourceIndex = sourceIndex;
            MachineIndex = machineIndex;
        }

        #endregion

        #region Accessors

        /// <inheritdoc/>
        public override string? GetName() => null;

        /// <inheritdoc/>
        public override void SetName(string? name) { }

        #endregion

        #region Cloning Methods

        /// <inheritdoc/>
        public override object Clone() => new Blank(GetInternalClone());

        /// <inheritdoc/>
        public override Data.Models.Metadata.Blank GetInternalClone()
            => _internal.Clone() as Data.Models.Metadata.Blank ?? new();

        #endregion

        #region Comparision Methods

        /// <inheritdoc/>
        public override bool Equals(DatItem? other)
        {
            // If the other item is null
            if (other is null)
                return false;

            // If the type matches
            if (other is Blank otherBlank)
                return _internal.Equals(otherBlank._internal);

            // Everything else fails
            return false;
        }

        #endregion
    }
}
