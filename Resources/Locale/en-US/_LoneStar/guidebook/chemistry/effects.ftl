
reagent-effect-guidebook-deal-stamina-damage =
    { $chance ->
        [1] { $deltasign ->
                [1] Inflicts
                *[-1] Recovers
            }
        *[other]
            { $deltasign ->
                [1] inflict
                *[-1] recover
            }
    } [color=cyan]{ $amount }[/color] { $immediate ->
                    [true] immediate
                    *[false] overtime
                  } stamina damage
