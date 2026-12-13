#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.WiseInstaller.Actions
{
    /// <summary>
    /// Base class for all function call data types
    /// </summary>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(AddDirectoryToPath))]
    [JsonDerivedType(typeof(AddToAutoexecBat))]
    [JsonDerivedType(typeof(AddToConfigSys))]
    [JsonDerivedType(typeof(AddToSystemIni))]
    [JsonDerivedType(typeof(CheckConfiguration))]
    [JsonDerivedType(typeof(CheckDiskSpace))]
    [JsonDerivedType(typeof(CheckHttpConnection))]
    [JsonDerivedType(typeof(CheckIfFileDirExists))]
    [JsonDerivedType(typeof(ExitInstallation))]
    [JsonDerivedType(typeof(ExternalDllCall))]
    [JsonDerivedType(typeof(FindFileInPath))]
    [JsonDerivedType(typeof(GetEnvironmentVariable))]
    [JsonDerivedType(typeof(GetRegistryKeyValue))]
    [JsonDerivedType(typeof(InsertLineIntoTextFile))]
    [JsonDerivedType(typeof(InstallDirectXComponents))]
    [JsonDerivedType(typeof(ParseString))]
    [JsonDerivedType(typeof(PostToHttpServer))]
    [JsonDerivedType(typeof(PromptForFilename))]
    [JsonDerivedType(typeof(ReadIniValue))]
    [JsonDerivedType(typeof(ReadUpdateTextFile))]
    [JsonDerivedType(typeof(ReadWriteBinaryFile))]
    [JsonDerivedType(typeof(RegisterFont))]
    [JsonDerivedType(typeof(SearchForFile))]
    [JsonDerivedType(typeof(SelfRegisterOCXsDLLs))]
    [JsonDerivedType(typeof(SetFileAttributes))]
    [JsonDerivedType(typeof(SetFilesBuffers))]
    [JsonDerivedType(typeof(SetVariable))]
    [JsonDerivedType(typeof(StartStopService))]
    [JsonDerivedType(typeof(Win32SystemDirectory))]
    [JsonDerivedType(typeof(WizardBlockLoop))]
#endif
    public abstract class FunctionData { }
}
