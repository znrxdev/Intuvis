# Installs the Windows prototype for the current user and adds its folder to the user PATH.
$ErrorActionPreference = 'Stop'

if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
    throw 'The Intuvis installer requires Windows.'
}

function Add-IntuvisToUserPath([string] $InstallDirectory) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Environment')
    try {
        $rawPath = $key.GetValue('Path', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
        if ($null -eq $rawPath) {
            $kind = [Microsoft.Win32.RegistryValueKind]::ExpandString
        } else {
            $kind = $key.GetValueKind('Path')
            if ($kind -notin @([Microsoft.Win32.RegistryValueKind]::String, [Microsoft.Win32.RegistryValueKind]::ExpandString)) {
                throw 'The existing user PATH has an unsupported registry type.'
            }
        }

        foreach ($entry in ([string] $rawPath).Split(';')) {
            $directory = $entry.Trim().Trim('"')
            if ($kind -eq [Microsoft.Win32.RegistryValueKind]::ExpandString) {
                $directory = [Environment]::ExpandEnvironmentVariables($directory)
            }
            $directory = $directory.Replace('/', '\').TrimEnd('\')
            if ([StringComparer]::OrdinalIgnoreCase.Equals($directory, $InstallDirectory)) {
                return $false
            }
        }

        # Preserve the original value and its registry type, including expandable entries.
        $newPath = if ([string]::IsNullOrEmpty($rawPath)) { $InstallDirectory } else { "$rawPath;$InstallDirectory" }
        $key.SetValue('Path', $newPath, $kind)
        return $true
    } finally {
        $key.Dispose()
    }
}

function Send-IntuvisEnvironmentNotification {
    if (-not ('IntuvisInstallation.EnvironmentNotification' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

namespace IntuvisInstallation
{
    public static class EnvironmentNotification
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr window, uint message, UIntPtr wParam, string lParam,
            uint flags, uint timeout, out UIntPtr result);
    }
}
'@
    }

    # WM_SETTINGCHANGE with Environment lets Explorer refresh its child-process environment.
    $result = [UIntPtr]::Zero
    $sent = [IntuvisInstallation.EnvironmentNotification]::SendMessageTimeout(
        [IntPtr] 0xffff, 0x001a, [UIntPtr]::Zero, 'Environment', 0x0002, 250, [ref] $result)
    if ($sent -eq [IntPtr]::Zero) {
        Write-Warning 'Windows did not confirm the PATH refresh. Sign out and back in if a fresh terminal still cannot find Intuvis.'
    }
}

$programs = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)) 'Programs'
$installDirectory = Join-Path $programs 'Intuvis'
$project = Join-Path $PSScriptRoot '../src/Intuvis.Desktop/Intuvis.Desktop.csproj'
$user = [Security.Principal.WindowsIdentity]::GetCurrent()
try { $mutexName = "Local\Intuvis-Install-$($user.User.Value)" }
finally { $user.Dispose() }
$mutex = [Threading.Mutex]::new($false, $mutexName)

try {
    try {
        if (-not $mutex.WaitOne(0)) { throw 'An Intuvis installation is already in progress.' }
    } catch [Threading.AbandonedMutexException] {
        # A previous process exited. The install can safely start with a new staging folder.
    }

    try {
        if (Test-Path -LiteralPath $installDirectory) {
            $installed = Get-Item -LiteralPath $installDirectory
            if (-not $installed.PSIsContainer -or ($installed.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
                -not (Test-Path -LiteralPath (Join-Path $installDirectory 'Intuvis.deps.json') -PathType Leaf)) {
                throw "The installation path is occupied by an unrecognized item: $installDirectory"
            }
        }

        $suffix = [Guid]::NewGuid().ToString('N')
        $staging = Join-Path $programs "Intuvis.staging-$suffix"
        $backup = Join-Path $programs "Intuvis.backup-$suffix"
        try {
            & dotnet publish $project -c Release -r win-x64 --self-contained false -o $staging
            if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $staging 'Intuvis.exe') -PathType Leaf)) {
                throw 'Intuvis publish failed.'
            }

            if (Test-Path -LiteralPath $installDirectory) {
                [IO.Directory]::Move($installDirectory, $backup)
            }
            try {
                [IO.Directory]::Move($staging, $installDirectory)
            } catch {
                if (Test-Path -LiteralPath $backup) { [IO.Directory]::Move($backup, $installDirectory) }
                throw
            }
        } finally {
            if ((Test-Path -LiteralPath $staging -PathType Container) -and
                [IO.Path]::GetDirectoryName((Resolve-Path -LiteralPath $staging).Path) -eq $programs) {
                Remove-Item -LiteralPath $staging -Recurse -Force
            }
        }

        if (Add-IntuvisToUserPath $installDirectory) { Send-IntuvisEnvironmentNotification }
        Write-Output "Intuvis installed in $installDirectory"
        if (Test-Path -LiteralPath $backup) { Write-Output "Previous installation retained in $backup" }
        Write-Output 'Open a fresh terminal to use intuvis.'
    } finally {
        $mutex.ReleaseMutex()
    }
} finally {
    $mutex.Dispose()
}
