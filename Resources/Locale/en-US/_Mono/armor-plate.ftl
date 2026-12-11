# Gameplay
armor-plate-break = Your {$plateName} has shattered!

# ArmorPlateHolder examine
armor-plate-holder-examine-damagable = Has an [color=yellow]{$plateName}[/color] installed. Durability: [color={$durabilityColor}]{$percent}%[/color]
armor-plate-holder-examine-indestructable = Has an [color=yellow]{$plateName}[/color] installed. Durability: [color=cyan]Indestructable[/color]
armor-plate-holder-examine-no-plate = No armor plate installed.
armor-plate-holder-examine-no-storage = No storage compartment for armor plates.
armor-plate-holder-examine-uncertain-item = Something else is inside the plate carrier.

# ArmorPlateItem examine
armor-plate-item-examine-damagable = Durability: [color={$durabilityColor}]{$percent}%[/color]
armor-plate-item-examine-indestructable = Durability: [color=cyan]It cant break.[/color]

# Armor inspect button
armor-plate-examinable-verb-message = Examine protection and durability characteristics.

armor-plate-attributes-examine = This armor plate:
armor-plate-initial-damagable = Is rated for [color=yellow]{ $durability }[/color] standard units of damage.
armor-plate-initial-indestructable = Is [color=cyan]Indestructable[/color].
armor-plate-speed-display =
    { $deltasign ->
        [-1] Increases your {$gait} by [color=yellow]{$speedPercent}%[/color].
         [0] Doesn't affect your speed.
         [1] Decreases your {$gait} by [color=yellow]{$speedPercent}%[/color].
        *[other] Shouldn't be have this speed value!
    }
armor-plate-gait-speed = speed
armor-plate-gait-walk = walking speed
armor-plate-gait-sprint = running speed
armor-plate-ratios-display =
    { $deltasign ->
        [-1] [color=cyan]Absorbs[/color] [color=yellow]{$ratioPercent}%[/color] of [color=yellow]{$dmgType}[/color]{ $hasDurabilityDamage ->
            [true] {" "}and takes it as [color=yellow]x{$multiplier}[/color] durability damage.
            *[false] .
        }
         [0] Is unaffected by {$dmgType}
         [1] [color=fuchsia]Amplifies[/color] [color=yellow]{$dmgType}[/color] by [color=yellow]{$ratioPercent}%[/color]{ $hasDurabilityDamage ->
            [true] {" "}and takes the added damage as [color=yellow]x{$multiplier}[/color] durability damage.
            *[false] .
        }
        *[other] {$dmgType} shouldn't have this absorption value!
    }
armor-plate-stamina-value = Inflicts [color=yellow]{$multiplier}%[/color] of absorbed damage as stamina damage.

# Unsure
armor-plate-examinable-verb-text = Plate attributes
