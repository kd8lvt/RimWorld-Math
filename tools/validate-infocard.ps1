Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$defsPath = Join-Path $repoRoot 'Defs\InfoCardDef.xml'
$languagePath = Join-Path $repoRoot 'Languages\English\Keyed\English.xml'

[xml]$defs = Get-Content -Raw $defsPath
[xml]$language = Get-Content -Raw $languagePath

$languageKeys = @{}
foreach ($node in $language.LanguageData.ChildNodes) {
	if ($node.NodeType -eq [System.Xml.XmlNodeType]::Element) {
		$languageKeys[$node.Name] = $true
	}
}

$categoryNames = @{}
foreach ($node in @($defs.Defs.StatCategoryDef)) {
	if ($node.defName) {
		$categoryNames[[string]$node.defName] = $true
	}
}

$errors = New-Object System.Collections.Generic.List[string]
$tabs = @($defs.Defs.ChildNodes | Where-Object {
	$_.NodeType -eq [System.Xml.XmlNodeType]::Element -and $_.Name -like '*MathInfoCardTabDef'
})

if ($tabs.Count -eq 0) {
	$errors.Add('No MathInfoCardTabDef nodes were found in Defs/InfoCardDef.xml.')
}

foreach ($tab in $tabs) {
	$tabName = [string]$tab.defName
	$labelKey = [string]$tab.labelKey
	if ($labelKey -and -not $languageKeys.ContainsKey($labelKey)) {
		$errors.Add("Tab '$tabName' is missing label key '$labelKey'.")
	}

	foreach ($section in @($tab.sections.li)) {
		$categoryDefName = [string]$section.categoryDefName
		if ($categoryDefName -and -not $categoryNames.ContainsKey($categoryDefName)) {
			$errors.Add("Tab '$tabName' references missing category '$categoryDefName'.")
		}

		$contentMode = if ($section.PSObject.Properties['contentMode']) { [string]$section.contentMode } else { '' }
		if ($contentMode -and $contentMode -ne 'StaticEntries') {
			continue
		}

		$entries = if ($section.PSObject.Properties['entries']) { @($section.entries.li) } else { @() }
		foreach ($entry in $entries) {
			$entryLabelKey = if ($entry.PSObject.Properties['labelKey']) { [string]$entry.labelKey } else { '' }
			$translateLabel = if ($entry.PSObject.Properties['translateLabel']) { [string]$entry.translateLabel } else { '' }
			if ($entryLabelKey -and $translateLabel -ne 'false' -and -not $languageKeys.ContainsKey($entryLabelKey)) {
				$errors.Add("Tab '$tabName' is missing entry label key '$entryLabelKey'.")
			}

			$entryDescriptionKey = if ($entry.PSObject.Properties['descriptionKey']) { [string]$entry.descriptionKey } else { '' }
			if ($entryDescriptionKey -and -not $languageKeys.ContainsKey($entryDescriptionKey)) {
				$errors.Add("Tab '$tabName' is missing entry description key '$entryDescriptionKey'.")
			}
		}
	}
}

if ($errors.Count -gt 0) {
	Write-Output "Info card validation failed."
	foreach ($validationError in $errors) {
		Write-Output "- $validationError"
	}
	exit 1
}

Write-Output "Info card validation passed."
Write-Output "- Tabs checked: $($tabs.Count)"
Write-Output "- Categories checked: $($categoryNames.Count)"
Write-Output "- Language keys loaded: $($languageKeys.Count)"
