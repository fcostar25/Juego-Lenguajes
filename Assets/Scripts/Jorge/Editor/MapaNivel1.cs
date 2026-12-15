namespace Superficie.EditorNivel
{
    /// <summary>
    /// Mapa del Nivel 1 (Superficie). Cada caracter es una celda de 1x1 (16 px).
    /// La primera fila es la de ARRIBA. Para modificar el nivel edita los caracteres y
    /// vuelve a ejecutar el menu  Jorge > Construir Nivel Superficie (Nivel1).
    ///
    ///   #  suelo solido            =  plataforma de madera (se atraviesa desde abajo)
    ///   ~  agua (precipicio)       _  plataforma de piedra pequena de la arena
    ///   e  espada (se recoge al pasar)
    ///   P  inicio del jugador      k  checkpoint (bandera)
    ///   o  orco    c  caracol    a  abeja    j  jabali
    ///   |  pared de entrada a la arena (se cierra al empezar la pelea)
    ///   >  punto donde empieza la pelea     G  jefe (Mecha-stone Golem)
    ///   O  portal (aparece al ganar)
    /// </summary>
    public static class MapaNivel1
    {
        public static readonly string[] Filas =
        {
            "##                                                                                                                                                                                               #######",
            "##                                                                                                                                                                                               #######",
            "##                                                                                                                                                                                               #######",
            "##                                                                                                                                                                                               #######",
            "##                                                                                                                                                                                               #######",
            "##                                       a                       a                                                                                                                               #######",
            "##                                                                                              a                                        a                                                       #######",
            "##                                      ===                            ===                                                                                                                       #######",
            "##                 ===                                        ===                                                                                                                                #######",
            "##                                                                 ===                   o       ===                            ===                                                __            #######",
            "##                                c #####                ===                          ######                                                                                                     #######",
            "##  P    e    ###        o       ###########     o                            k     ########          c    o               j          c            o       j        k       |  >       O     G   #######",
            "##############################   #######################                    ###################################   ###########################   ########################################################",
            "##############################~~~#######################~~~~~~~~~~~~~~~~~~~~###################################~~~###########################~~~########################################################",
            "##############################~~~#######################~~~~~~~~~~~~~~~~~~~~###################################~~~###########################~~~########################################################",
            "##############################~~~#######################~~~~~~~~~~~~~~~~~~~~###################################~~~###########################~~~########################################################"
        };
    }
}
