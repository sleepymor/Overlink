param([string]$ScenePath)
$root = 'E:\Games\Overlink'
$guidMap = @{}
Get-ChildItem -Path "$root\Assets" -Filter *.meta -Recurse -File | ForEach-Object {
  $line = Select-String -Path $_.FullName -Pattern '^guid: ([0-9a-f]+)' | Select-Object -First 1
  if ($line) {
    $g = $line.Matches[0].Groups[1].Value
    $rel = $_.FullName.Substring($root.Length + 1) -replace '\.meta$', ''
    $guidMap[$g] = $rel
  }
}
Get-ChildItem -Path "$root\Library\PackageCache" -Filter *.cs.meta -Recurse -File | ForEach-Object {
  $line = Select-String -Path $_.FullName -Pattern '^guid: ([0-9a-f]+)' | Select-Object -First 1
  if ($line) {
    $g = $line.Matches[0].Groups[1].Value
    if (-not $guidMap.ContainsKey($g)) { $guidMap[$g] = 'PKG:' + $_.Name -replace '\.meta$', '' }
  }
}
$text = Get-Content -Raw -LiteralPath $ScenePath
$docs = $text -split '(?m)^--- '
$goNames = @{}
$goActive = @{}
$comps = New-Object System.Collections.Generic.List[object]
$prefabs = New-Object System.Collections.Generic.List[object]
foreach ($d in $docs) {
  if ($d -notmatch '^!u!(\d+) &(-?\d+)') { continue }
  $type = $Matches[1]; $id = $Matches[2]
  if ($type -eq '1') {
    if ($d -match '(?m)^  m_Name: (.*)$') { $goNames[$id] = $Matches[1].Trim() }
    if ($d -match '(?m)^  m_IsActive: (\d)') { $goActive[$id] = $Matches[1] }
  }
  elseif ($type -eq '114') {
    $go = '?'; $sc = ''
    if ($d -match '(?m)^  m_GameObject: \{fileID: (-?\d+)\}') { $go = $Matches[1] }
    if ($d -match 'm_Script: \{fileID: -?\d+, guid: ([0-9a-f]+)') { $sc = $Matches[1] }
    $comps.Add([pscustomobject]@{ Go = $go; Script = $sc; Id = $id })
  }
  elseif ($type -eq '1001') {
    $src = ''
    if ($d -match 'm_SourcePrefab: \{fileID: -?\d+, guid: ([0-9a-f]+)') { $src = $Matches[1] }
    $name = ''
    if ($d -match 'm_Name\b[^\n]*\n?') { }
    $prefabs.Add([pscustomobject]@{ Id = $id; Src = $src })
  }
}
"== MonoBehaviour components ($($comps.Count)) =="
$comps | ForEach-Object {
  $n = $goNames[$_.Go]; if (-not $n) { $n = '?' + $_.Go }
  $s = if ($_.Script) { if ($guidMap.ContainsKey($_.Script)) { $guidMap[$_.Script] } else { 'UNRESOLVED:' + $_.Script } } else { '(no script)' }
  $a = $goActive[$_.Go]
  "{0} | go={1} active={2} | comp={3} | {4}" -f $n, $_.Go, $a, $_.Id, $s
} | Sort-Object
"== GameObjects ($($goNames.Count)) =="
$goNames.GetEnumerator() | ForEach-Object { "{0} | {1} | active={2}" -f $_.Value, $_.Key, $goActive[$_.Key] } | Sort-Object
"== Prefab instances ($($prefabs.Count)) =="
$prefabs | ForEach-Object { $s = if ($guidMap.ContainsKey($_.Src)) { $guidMap[$_.Src] } else { 'UNRESOLVED:' + $_.Src }; "{0} | {1}" -f $_.Id, $s }
