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
    '3 definitions, 2 files, 0 ignored, 0 unresolved, 0 missing files, 0 warnings'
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
    '0 definitions, 0 files, 2 ignored, 0 unresolved, 0 missing files, 0 warnings'
)

Test-Resolution -Requests 'maptable,maptable_core_base' -Expected @(
    '  map01 -> maptableentry,core_frontend'
    'maptableentry,core_frontend *'
)

Test-Resolution -Requests 'ignore_type,xanim|xmodel', 'scriptbundle,cin_gen_player_hack_start' -Expected @(
    '  object1_MainAnim -> xanim,pb_gameobject_powerswitch_on'
    '  object1_Model -> xmodel,c_hro_castillo_base_viewbody'
)

Test-Resolution -Requests 'ignore_type,xmodel|fx', 'scriptbundle,c_zom_der_zombie_gib_def' -Expected @(
    'gibcharacterdef,c_zom_der_zombie_gib_def *'
    '  head_gibfx -> fx,impacts/fx_bul_impact_blood_head_fatal_exit'
    '  leftarm_gibmodel -> xmodel,c_zom_zod_zombie_fem_body1_g_larmspawn'
)

Test-Resolution -Requests 'ignore_type,image|material', 'customizationtablecolor,cc_c_t7_mp_warrior_body1' -Expected @(
    '  p1_base_material_1 -> material,mc/mtl_c_t7_warrior_body1_arm_b1'
    '  p1_camo_mask_1 -> image,i_cc_c_t7_mp_warrior_body1_arm_b1_m1'
)
