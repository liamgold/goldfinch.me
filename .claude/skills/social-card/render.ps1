#requires -Version 7
<#
.SYNOPSIS
Renders a social card template to a 1200 x 630 PNG.

.DESCRIPTION
The default template replaces the site's default card. The others save to the path the site looks
for, based on -Page. Use -Output to save somewhere else, for example to compare options.

.EXAMPLE
./render.ps1 -Template title-image -Page blog/my-post -Title 'My post' -Image C:\shots\feature.png
#>
param(
    [Parameter(Mandatory)]
    [ValidateSet('default', 'title', 'title-image', 'image')]
    [string] $Template,

    # The page's URL path, for example blog/my-post. Git Bash changes values that start with a slash.
    [string] $Page,

    [string] $Title,
    [string] $Image,

    # Removes the liam@goldfinch badge. Meant for the image template.
    [switch] $NoBadge,

    [string] $Output
)

$ErrorActionPreference = 'Stop'

if ($Template -like 'title*' -and -not $Title) { throw "The $Template template needs -Title." }
if ($Template -like '*image' -and -not $Image) { throw "The $Template template needs -Image." }

$repo = (Resolve-Path "$PSScriptRoot/../../..").Path
$images = "$repo/src/Goldfinch.Web/wwwroot/images"

if (-not $Output) {
    if ($Template -eq 'default') {
        $Output = "$images/social-card.png"
    }
    elseif ($Page -match '^/?[a-z0-9!-]+(/[a-z0-9!-]+)*$') {
        $Output = "$images/social/$($Page.TrimStart('/')).png"
    }
    else {
        throw 'Add -Page with the page''s URL path, such as blog/my-post. The home page always uses the default card.'
    }
}

$playwright = Get-ChildItem "$repo/tests/Goldfinch.Tests.E2E/bin" -Recurse -Filter playwright.ps1 -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $playwright) { throw 'Playwright is missing. Run "dotnet build tests/Goldfinch.Tests.E2E" first.' }

$query = @()
if ($Title) { $query += 'title=' + [uri]::EscapeDataString($Title) }
if ($Image) { $query += 'image=' + [uri]::EscapeDataString(([uri](Resolve-Path $Image).Path).AbsoluteUri) }
if ($NoBadge) { $query += 'badge=off' }

$url = ([uri]"$PSScriptRoot/templates/$Template.html").AbsoluteUri
if ($query) { $url += '?' + ($query -join '&') }

$path = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null

# A child process, because playwright.ps1 ends with exit, which would also end this script's caller.
pwsh -NoProfile -File $playwright.FullName screenshot --viewport-size=1200,630 --timeout=15000 --wait-for-selector='body[data-ready]' $url $path
if ($LASTEXITCODE -ne 0) { throw 'The card did not render. Check that the image opens in a browser.' }
