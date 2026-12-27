using System;
using Game.Ids;

namespace Game.Tools.Inspector.Editor
{
    /// <summary>
    /// Помечает строковое поле идентификатора: инспектор Odin рисует его выпадающим списком из каталога.
    /// Атрибут добавляется автоматически процессором <see cref="IdFieldProcessor"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class IdDropdownAttribute : Attribute
    {
        /// <summary>
        /// Вид поля: по нему каталог определяет категории допустимых идентификаторов.
        /// </summary>
        public IdFieldKind Field { get; }

        /// <summary>
        /// Создаёт атрибут выпадающего списка для указанного вида поля.
        /// </summary>
        public IdDropdownAttribute(IdFieldKind field)
        {
            Field = field;
        }
    }
}
