using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.Atari7800;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Cart))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class Atari7800CartPrinterContext : JsonSerializerContext { }
#endif

    public partial class Atari7800Cart : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = Atari7800CartPrinterContext.Default.Cart;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("Atari 7800 Cart Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            Print(builder, Model.Header);

            //builder.AppendLine(Model.Data, "ROM Data");
            builder.AppendLine(Model.Data.Length, "ROM Data Length");
        }

        private static void Print(StringBuilder builder, Header? header)
        {
            builder.AppendLine("  Header Information:");
            builder.AppendLine("  -------------------------");
            if (header is null)
            {
                builder.AppendLine("  No header present");
                builder.AppendLine();
                return;
            }

            builder.AppendLine(header.HeaderVersion, "  Header version");
            builder.AppendLine(header.MagicText, "  Magic text");
            builder.AppendLine(Encoding.ASCII.GetString(header.MagicText).TrimEnd('\0'), "  Magic text (ASCII)");
            builder.AppendLine(header.CartTitle, "  Cart title");
            builder.AppendLine(Encoding.ASCII.GetString(header.CartTitle).TrimEnd('\0'), "  Cart title (ASCII)");
            builder.AppendLine(header.RomSizeWithoutHeader, "  ROM size without header");

            string cartType = header.CartType.FromCartType();
            builder.AppendLine(cartType, "  Cart type flags");

            string controller1Type = header.Controller1Type.FromControllerType();
            builder.AppendLine(controller1Type, "  Controller 1 type");

            string controller2Type = header.Controller2Type.FromControllerType();
            builder.AppendLine(controller2Type, "  Controller 2 type");

            string tvType = header.TVType.FromTVType();
            builder.AppendLine(tvType, "  TV type");

            string saveDevice = header.SaveDevice.FromSaveDevice();
            builder.AppendLine(saveDevice, "  Save device");

            builder.AppendLine(header.Reserved, "  Reserved");

            string slotPassthroughDevice = header.SlotPassthroughDevice.FromSlotPassthroughDevice();
            builder.AppendLine(slotPassthroughDevice, "  Slot passthrough device");

            if (header.HeaderVersion >= 4)
            {
                string mapper = header.Mapper.FromMapper();
                builder.AppendLine(mapper, "  Mapper");

                string mapperOptions = header.MapperOptions.FromMapperOptions();
                builder.AppendLine(mapperOptions, "  Mapper options");

                string audioDevice = header.AudioDevice.FromAudioDevice();
                builder.AppendLine(audioDevice, "  Audio device");

                string interrupt = header.Interrupt.FromInterrupt();
                builder.AppendLine(interrupt, "  Interrupt");

                builder.AppendLine(header.Padding, "  Padding");
            }
            else
            {
                builder.AppendLine(header.Padding, "  Padding");
            }

            builder.AppendLine(header.EndMagicText, "  End magic text");
            builder.AppendLine(Encoding.ASCII.GetString(header.EndMagicText).TrimEnd('\0'), "  End magic text (ASCII)");
            builder.AppendLine();
        }
    }
}
