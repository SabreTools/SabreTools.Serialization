#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.WiseInstaller.Actions
{
    /// <summary>
    /// Base class for all machine state data types
    /// </summary>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(AddTextToInstallLog))]
    [JsonDerivedType(typeof(CallDllFunction))]
    [JsonDerivedType(typeof(ConfigODBCDataSource))]
    [JsonDerivedType(typeof(CopyLocalFile))]
    [JsonDerivedType(typeof(CreateDirectory))]
    [JsonDerivedType(typeof(CustomDialogSet))]
    [JsonDerivedType(typeof(DeleteFile))]
    [JsonDerivedType(typeof(DisplayBillboard))]
    [JsonDerivedType(typeof(DisplayMessage))]
    [JsonDerivedType(typeof(EditIniFile))]
    [JsonDerivedType(typeof(EditRegistry))]
    [JsonDerivedType(typeof(ElseIfStatement))]
    [JsonDerivedType(typeof(ElseStatement))]
    [JsonDerivedType(typeof(EndBlockStatement))]
    [JsonDerivedType(typeof(EndUserDefinedAction))]
    [JsonDerivedType(typeof(ExecuteProgram))]
    [JsonDerivedType(typeof(GetSystemInformation))]
    [JsonDerivedType(typeof(GetTemporaryFilename))]
    [JsonDerivedType(typeof(IfWhileStatement))]
    [JsonDerivedType(typeof(IncludeScript))]
    [JsonDerivedType(typeof(InstallFile))]
    [JsonDerivedType(typeof(InvalidOperation))]
    [JsonDerivedType(typeof(NewEvent))]
    [JsonDerivedType(typeof(NoOp))]
    [JsonDerivedType(typeof(OpenCloseInstallLog))]
    [JsonDerivedType(typeof(PlayMultimediaFile))]
    [JsonDerivedType(typeof(RenameFileDirectory))]
    [JsonDerivedType(typeof(StartUserDefinedAction))]
    [JsonDerivedType(typeof(Unknown0x19))]
    [JsonDerivedType(typeof(Unknown0x24))]
    [JsonDerivedType(typeof(Unknown0x25))]
    [JsonDerivedType(typeof(UserDefinedActionStep))]
#endif
    public abstract class MachineStateData { }
}
