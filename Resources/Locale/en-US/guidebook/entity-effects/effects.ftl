
entity-effect-guidebook-adjust-solution-temperature-effect =
    { $chance ->
        [1] { $deltasign ->
                [1] Adds
                *[-1] Removes
            }
        *[other]
            { $deltasign ->
                [1] add
                *[-1] remove
            }
    } heat { $deltasign ->
                [1] to
                *[-1] from
           } the solution until it reaches { $deltasign ->
                [1] at most {NATURALFIXED($maxtemp, 2)}k
                *[-1] at least {NATURALFIXED($mintemp, 2)}k
            }
