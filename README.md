# Mathias's Stink Jars · PXE installation screen

**Open Preview.exe on a Windows desktop to see the screen.** It starts midway through a sample deployment, advances through real-world step names and simulates the transition from Windows PE to Windows. F11 toggles full screen, R replays and Esc closes the window. The preview uses sample hardware. It runs locally with .NET Framework 4.x.

## Prepare the runtime

The live design is a theme for Onevinn TSBackground. The host connects the display to Configuration Manager and relaunches it as the deployment moves between operating systems. This kit supplies the display, hardware collection, matching boot artwork, setup script and editable source. Obtain the host, its task-sequence examples and its x64 shell configuration from the publisher. These instructions target the publisher's 1.0.21143.01 package. [Onevinn download page](https://onevinn.schrewelius.it/Apps01.html) · [Publisher's ZIP](https://onevinn.schrewelius.it/Files/TSBackground/TSBackground.zip) · [Integration guide](https://onevinn.schrewelius.it/Files/TSBackground/TSBackground.pdf)

1. Extract both ZIPs on an administration workstation. In the Onevinn download, find the directory containing TSBackground.exe and TSBackground.exe.config.
2. Open Windows PowerShell in this kit's directory. Give the preparation script that vendor directory and a new output folder.

~~~powershell
.\Prepare-TSBackground.ps1 -RuntimeFolder 'C:\OSD\Onevinn\TSBackground' -Destination 'C:\OSD\MSJ-BootExtra'
~~~

3. Publish the resulting MSJ-BootExtra directory to the content-source share used by your site server. Its top-level child must be **TSBackground**. Inside that child, MsjDisplay.dll sits beside TSBackground.exe, Layout contains Deployment.xaml, and Backgrounds contains Background.jpg. Keep the vendor's x64 support files with the runtime.
4. Copy Assets\WinPE-Background.bmp to a path the site server can read. It carries the company branding and a waiting message while the interactive sequence is starting.

The preparation script works on a fresh copy. It selects the custom display and turns off the vendor's extra progress graphics, remote-control port and F8 capture in that copy. Configure vendor debug access according to your site's existing practice if you use it. The script performs no site or boot-image changes.

## Wire it into an x64 PXE boot image

Use an x64 pilot boot image and its corresponding test task sequence. Onevinn documents its WPF runtime with **WinPE-NetFx** and **WinPE-PowerShell**. Include their dependencies, including **WinPE-WMI** and **WinPE-Scripting**. Microsoft lists WPF as unsupported in generic WinPE, and Onevinn's published test matrix predates current Windows 11 ADKs. Boot the exact image and Windows build used at your site to validate this combination. [Onevinn requirements and test matrix](https://onevinn.schrewelius.it/Files/TSBackground/TSBackground.pdf) · [Microsoft WinPE optional components](https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/winpe-add-packages--optional-components-reference?view=windows-11)

1. In **Software Library → Operating Systems → Boot Images**, open the pilot image's **Properties → Optional Components**. Add the components above.
2. In **Customization**, enable the prestart command and **Include files for the prestart command**. Set the source to the UNC path of **MSJ-BootExtra**, one level above TSBackground.exe's directory. If you already use a prestart wizard, merge the extra files into its source and retain its command. For a boot image dedicated to this theme, the no-op command `cmd.exe /d /c exit 0` enables file inclusion. Under **Windows PE Background**, select the UNC path of WinPE-Background.bmp.
3. Incorporate the publisher's x64 **winpeshl.ini** from **Tools and Script → winpeshl → x64** following section 15 of the Onevinn guide. The shell starts TSBackground on every PE boot, including a later return to PE. Prestart alone covers only the first boot. Verify that the runtime path in the INI matches the included files in the image. If using the documented site-server injection method, temporarily stage the INI in the site's OSD\bin\x64 directory while updating this pilot image, then restore the previous INI or remove the temporary copy if there was no previous file. That source directory is shared by boot-image rebuilds.
4. Update the pilot boot image on the PXE-enabled distribution points, wait for successful distribution, and assign this boot image to the pilot task sequence. [Boot image settings](https://learn.microsoft.com/en-us/intune/configmgr/osd/get-started/manage-boot-images) · [Onevinn boot integration, sections 14–15](https://onevinn.schrewelius.it/Files/TSBackground/TSBackground.pdf)

## Place the task-sequence steps

Import the example sequence supplied in Onevinn's **TS Steps Example** folder as a reference. Copy its named steps to the corresponding positions in your own sequence. The normal display uses the vendor grid named **General**.

| Position | Step and settings |
| --- | --- |
| First in WinPE | Copy the vendor **TSBackgroundInit** step. Match its error-group step count parameter to your sequence as described in the vendor guide. |
| Immediately after initialization | Add **Run PowerShell Script** named **Capture deployment hardware**. Paste TaskSequence\Capture-Hardware.ps1 as an inline script, or reference it in a distributed package. Run it in the default task-sequence account. This writes the run's UTC start time once and collects hardware. |
| Normal installation groups | Use **Set Task Sequence Variable** with **TSBStatus = General** if your existing sequence sets layout names. The screen reads the current action automatically as steps run. |
| After Apply Operating System Image, before Setup Windows and ConfigMgr | Copy the vendor **CopyTSBToHdd** step. It stages the runtime for full Windows. The staged copy must include MsjDisplay.dll and Layout\Deployment.xaml alongside the vendor files. |
| After Setup Windows and ConfigMgr | Run **Capture deployment hardware** again to pick up drivers or hardware providers that were unavailable in PE. This preserves the first timestamp and earlier successful readings. |
| Success path, after all installation work | Arrange the vendor's final restart/cleanup as part of your site's **SMSTSPostAction**. When the only post-action is a restart, the command can be `shutdown.exe /r /t 0`. Preserve any existing post-action work in the same final command or script. Copy the vendor step named **Status (Success)** as the final success marker. It sets **TSBStatus = Success**. |
| Existing failure branch | In its first error-capture step, save the failing action and return code using the lines below. Use the vendor error handling and set **TSBStatus = Error**. Keep the branch's original error-reporting and return-code behavior. |

For the failure details, place these lines **inside the same script** that first captures the existing error, before that script does any other work. A separately inserted successful step can change the last-action values before the original handler reads them.

~~~powershell
$msjEnv = New-Object -ComObject Microsoft.SMS.TSEnvironment
$msjEnv.Value('MSJFailedAction') = $msjEnv.Value('_SMSTSLastActionName')
$msjCode = $msjEnv.Value('_SMSTSLastActionRetCode')
if ($msjCode -match '^-?\d+$') {
    $msjCode = '0x{0:X8}' -f ([int64]$msjCode -band 0xFFFFFFFFL)
}
$msjEnv.Value('MSJFailedCode') = [string]$msjCode
~~~

Firmware, the PXE download and Windows-owned setup screens have their own display. The static artwork first appears in WinPE. The live screen returns when the host and task sequence resume, with the same elapsed-time origin. [Microsoft's PXE and progress-window sequence](https://learn.microsoft.com/en-us/intune/configmgr/osd/understand/user-experience) · [Onevinn disk handoff and final cleanup](https://onevinn.schrewelius.it/Files/TSBackground/TSBackground.pdf)

## What the screen measures

| Reading | Source and behavior |
| --- | --- |
| Current task and sequence | _SMSTSCurrentActionName and _SMSTSPackageName. Step labels follow changes in the actual sequence. |
| Percentage | Floor of 100 × current instruction / instruction count. Uses _SMSTSNextInstructionPointer and _SMSTSInstructionTableSize, with the documented alternate pointer spelling and the host's TSBCurrentAction / TSBFinalAction pair as fallbacks. Conditions and groups can cause jumps. A long action can hold the same percentage. The last running step stays at 99% until the explicit success marker. Missing counters show a dash. |
| Elapsed time | MSJStartUtc is a custom task-sequence variable. Capturing again after a reboot reuses it, so elapsed time includes the reboot. Before an anchor is available, the screen uses the host's TSBElapsedTime. Accurate wall time depends on a consistent system clock between PE and Windows. |
| Hardware | Local WMI supplies manufacturer/model, processor, installed memory, physical disk capacity and BIOS serial. Memory uses GiB. Storage sums physical disks reporting a size in decimal GB/TB and includes a disk count for multiple disks. Attached storage can contribute to the total. |
| Device name | OSDComputerName with _SMSTSMachineName as a fallback. An early PE name may change when your naming step runs. |

[Microsoft's progress counters](https://learn.microsoft.com/en-us/intune/configmgr/develop/reference/core/clients/client-classes/iprogressui--showactionprogress-method) · [Task-sequence variable reference](https://learn.microsoft.com/en-us/intune/configmgr/osd/understand/task-sequence-variables)

## Check the handoff on a pilot PC

During PXE, check the branded waiting artwork and normal sequence selection. During a long action, compare the displayed action with smsts.log. Record the elapsed time just before **Setup Windows and ConfigMgr**, then check it again when the screen returns. Repeat across a later **Restart Computer** step. Compare the hardware fields with the pilot device and confirm the success branch shows 100% and reaches the normal Windows sign-in screen after cleanup.

If the screen is present only in PE, check that **CopyTSBToHdd** ran in the right position and that the same display assembly and layout reached the target Windows volume. If values are blank, check the inline capture step's return and WMI warnings in smsts.log. If a vendor progress graphic overlays the theme, check that the prepared config reached both environments. The included local preview validates rendering and sample transitions. An end-to-end PXE run requires a Configuration Manager site.

## Edit and rebuild

Layout\Deployment.xaml binds the host's fields to the view. Source\DeploymentPanel.cs controls layout, Source\Instrument.cs draws the jar and branding, and Source\Readings.cs interprets progress and time. Run Source\Build.ps1 on x64 Windows with desktop .NET Framework 4.x to rebuild MsjDisplay.dll and Preview.exe. The supplied binaries are unsigned.

After changing the brand design, regenerate the two boot images with these commands.

~~~powershell
Start-Process .\Preview.exe -ArgumentList '--wallpaper Assets\Background.jpg 1920 1080' -Wait
Start-Process .\Preview.exe -ArgumentList '--wallpaper Assets\WinPE-Background.bmp 1920 1080' -Wait
~~~
