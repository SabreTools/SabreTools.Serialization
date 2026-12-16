using System.IO;
using SabreTools.Data.Models.PCEngineCDROM;
using SabreTools.IO.Extensions;
using SabreTools.Matching;
using SabreTools.Numerics.Extensions;

#pragma warning disable IDE0017 // Simplify object initialization
namespace SabreTools.Serialization.Readers
{
    public class PCEngineCDROM : BaseBinaryReader<Header>
    {
        /// <inheritdoc/>
        public override Header? Deserialize(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead)
                return null;

            // Simple check for a valid stream length
            if (data.Length - data.Position < 2 * Constants.SectorSize)
                return null;

            try
            {
                // Verify expected signature
                var magic = data.PeekBytes(16);
                if (!magic.EqualsExactly(Constants.MagicBytes))
                    return null;

                // Deserialize the Header
                var header = new Header();
                header.BootSector = ParseBootSector(data);
                header.IPL = ParseIPL(data);

                return header;
            }
            catch
            {
                // Ignore the actual error
                return null;
            }
        }

        /// <summary>
        /// Parse a Stream into a BootSector
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled BootSector on success, null on error</returns>
        public static BootSector ParseBootSector(Stream data)
        {
            var obj = new BootSector();

            obj.CopyrightString = data.ReadBytes(806);
            obj.BootROM = data.ReadBytes(432);
            obj.Padding = data.ReadBytes(810);

            return obj;
        }

        /// <summary>
        /// Parse a Stream into a IPL
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled IPL on success, null on error</returns>
        public static IPL ParseIPL(Stream data)
        {
            var obj = new IPL();

            obj.IPLBLK = data.ReadUInt24BigEndian();
            obj.IPLBLN = data.ReadByteValue();
            obj.IPLSTA = data.ReadUInt16LittleEndian();
            obj.IPLJMP = data.ReadUInt16LittleEndian();
            obj.IPLMPR = data.ReadBytes(5);
            obj.OpenMode = (OpenMode)data.ReadByteValue();
            obj.GRPBLK = data.ReadUInt24BigEndian();
            obj.GRPBLN = data.ReadByteValue();
            obj.GRPADR = data.ReadUInt16LittleEndian();
            obj.ADPBLK = data.ReadUInt24BigEndian();
            obj.ADPBLN = data.ReadByteValue();
            obj.ADPRATE = data.ReadByteValue();
            obj.Reserved = data.ReadBytes(7);
            obj.SystemString = data.ReadBytes(24);
            obj.CopyrightString = data.ReadBytes(50);
            obj.ProgramName = data.ReadBytes(16);
            obj.AdditionalString = data.ReadBytes(6);

            return obj;
        }
    }
}
