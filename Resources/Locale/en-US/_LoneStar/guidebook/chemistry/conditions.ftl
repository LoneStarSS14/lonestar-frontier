
reagent-effect-condition-guidebook-typed-damage-threshold =
    the target has { $inverse ->
        [true] the target has at most
       *[false] the target has at least
    } {$changes}

reagent-effect-condition-guidebook-unique-bloodstream-chem-threshold =
    the bloodstream contains { $max ->
        [2147483648] { $min ->
                        [-1] any number of unique chemicals
                        [1] at least [color=cyan]1[/color] unique chemical
                       *[other] at least [color=cyan]{$min}[/color] unique chemicals
                     }
       *[other] { $min ->
                    [-1] { $max ->
                            [1] at most [color=cyan]1[/color] unique chemical
                           *[other] at most [color=cyan]{$max}[/color] unique chemicals
                         }
                   *[other] between [color=cyan]{$min}[/color] and [color=cyan]{$max}[/color] unique chemicals
                 }
    }
