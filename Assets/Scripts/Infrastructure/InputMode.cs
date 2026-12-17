namespace Vibora.Infrastructure
{
    /// <summary>A quién le llegan las teclas: a la víbora o al menú.</summary>
    public enum InputMode : byte
    {
        /// <summary>Las flechas encolan giros. Navegar, Cancelar y Saltear no hacen nada.</summary>
        Game,

        /// <summary>Las flechas mueven la selección y NO encolan giros (regla 18 de la spec de menús).</summary>
        Menu
    }
}
