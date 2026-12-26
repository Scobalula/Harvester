param([Parameter(Mandatory)][string]$Sdk)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\src\Harvester.Cli'
dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) {
    throw 'Build failed.'
}

$cli = Join-Path $project 'bin\Release\net11.0\Harvester.Cli.exe'

function Test-Resolution {
    param([string[]]$Requests, [string[]]$Expected)

    $result = & $cli $Sdk @Requests
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to resolve $Requests"
    }

    foreach ($line in $Expected) {
        if (!($result -like $line)) {
            throw "Missing output for $Requests matching $line"
        }
    }
}

Test-Resolution -Requests 'xmodel,SKYBOX_DEFAULT_DAY', 'xmodel,skybox_default_day' -Expected @(
    '  skinOverride -> material,mc/mtl_skybox_default_day'
    '  colorMap -> image,skybox_default_day_ft'
    'Pending parse xmodel,skybox_default_day *\t6_skybox.xmodel_bin'
    'Source image,skybox_default_day_ft *\skybox_default_day_ll.exr'
    '3 definitions, 2 files, 0 ignored, 0 unresolved, 0 missing files'
)

Test-Resolution -Requests 'material,mc/mtl_p7_shelf_metal_warehouse_support_yellow' -Expected @(
    'material,mtl_p7_shelf_metal_warehouse_support_grey *'
    '  parent -> mtl_p7_shelf_metal_warehouse_support_grey'
)

Test-Resolution -Requests 'ignore,core_common', 'ignore,zm_common', 'zbarrier,zmcore_basicwoodbarrier' -Expected @(
    'Ignored xmodel,p6_anim_zm_barricade_board_collision'
    '  tearAnim1 -> xanim,o_zombie_board_1_pull'
    'Pending parse fx,zombie/fx_barrier_window_build_zmb *\fx_barrier_window_build_zmb.efx'
)

Test-Resolution -Requests 'ignore_type,image|fx', 'image,unknown', 'fx,missing' -Expected @(
    '0 definitions, 0 files, 2 ignored, 0 unresolved, 0 missing files'
)
