#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.PKZIP
{
    /// <summary>
    /// In order to allow different programs and different types
    /// of information to be stored in the 'extra' field in .ZIP
    /// files, the following structure MUST be used for all
    /// programs storing data in this field
    /// </summary>
    /// <see href="https://pkware.cachefly.net/webdocs/casestudies/APPNOTE.TXT"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(AS400ExtraFieldAttribute))]
    [JsonDerivedType(typeof(AesEncryptionStructure))]
    [JsonDerivedType(typeof(DataStreamAlignment))]
    [JsonDerivedType(typeof(ExtendedTimestampExtraField))]
    [JsonDerivedType(typeof(FWKCSMD5ExtraField))]
    [JsonDerivedType(typeof(InfoZIPUnicodeCommentExtraField))]
    [JsonDerivedType(typeof(InfoZIPUnicodePathExtraField))]
    [JsonDerivedType(typeof(KeyProviderRecordExtraField))]
    [JsonDerivedType(typeof(MVSExtraField))]
    [JsonDerivedType(typeof(MicrosoftOpenPackagingGrowthHint))]
    [JsonDerivedType(typeof(NTFSExtraField))]
    [JsonDerivedType(typeof(OS2ExtraField))]
    [JsonDerivedType(typeof(OS400ExtraField))]
    [JsonDerivedType(typeof(OpenVMSExtraField))]
    [JsonDerivedType(typeof(PKCS7EncryptionRecipientCertificateList))]
    [JsonDerivedType(typeof(PKCS7Store))]
    [JsonDerivedType(typeof(PatchDescriptorExtraField))]
    [JsonDerivedType(typeof(PolicyDecryptionKeyRecordExtraField))]
    [JsonDerivedType(typeof(PolicyKeyDataRecordRecordExtraField))]
    [JsonDerivedType(typeof(RecordManagementControls))]
    [JsonDerivedType(typeof(StrongEncryptionHeader))]
    [JsonDerivedType(typeof(UnixExtraField))]
    [JsonDerivedType(typeof(UnknownExtraField))]
    [JsonDerivedType(typeof(X509CentralDirectory))]
    [JsonDerivedType(typeof(X509IndividualFile))]
    [JsonDerivedType(typeof(ZOSExtraFieldAttribute))]
    [JsonDerivedType(typeof(Zip64ExtendedInformationExtraField))]
    [JsonDerivedType(typeof(ZipItMacintoshExtraField))]
    [JsonDerivedType(typeof(ZipItMacintoshShortDirectoryExtraField))]
    [JsonDerivedType(typeof(ZipItMacintoshShortFileExtraField))]
#endif
    public abstract class ExtensibleDataField
    {
        /// <summary>
        /// Header ID
        /// </summary>
        public HeaderID HeaderID { get; set; }

        /// <summary>
        /// Data Size
        /// </summary>
        public ushort DataSize { get; set; }
    }
}
