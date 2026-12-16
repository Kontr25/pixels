using System.Collections.Generic;
using Naninovel;
using UnityEngine;

namespace Game.Novel
{
    /// <summary>
    /// Сцена движка новеллы глазами проигрывателя: показан ли выбор и как спрятать всех актёров — персонажей, фоны,
    /// окна текста, выбор, — чтобы после сцены ничего не осталось поверх экрана игры.
    /// </summary>
    internal sealed class NovelStage
    {
        /// <summary>
        /// Хозяин обработчиков выбора: по ним видно, что выбор на экране.
        /// </summary>
        private readonly IChoiceHandlerManager _choices;

        /// <summary>
        /// Обработчики выбора: заполняется при каждой проверке выбора.
        /// </summary>
        private readonly List<IChoiceHandlerActor> _handlers = new List<IChoiceHandlerActor>();

        /// <summary>
        /// Варианты одного обработчика: заполняется при каждой проверке выбора.
        /// </summary>
        private readonly List<Choice> _shownChoices = new List<Choice>();

        /// <summary>
        /// Берёт хозяина обработчиков выбора у поднятого движка.
        /// </summary>
        public NovelStage()
        {
            _choices = Engine.GetServiceOrErr<IChoiceHandlerManager>();
        }

        /// <summary>
        /// Показан ли сейчас выбор: есть видимый обработчик выбора с вариантами.
        /// </summary>
        public bool IsChoiceShown()
        {
            _handlers.Clear();
            _choices.CollectActors(_handlers);

            foreach (var handler in _handlers)
            {
                if (!handler.Visible)
                    continue;

                _shownChoices.Clear();
                handler.CollectChoices(_shownChoices);

                if (_shownChoices.Count > 0)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Прячет всех актёров движка — персонажей, фоны, окна текста, выбор — за их обычное время из настроек
        /// движка или мгновенно (при <paramref name="immediate"/>) и ждёт, пока они исчезнут.
        /// </summary>
        public async Awaitable HideAllActors(bool immediate = false)
        {
            var hidings = new List<Awaitable>();

            foreach (var service in Engine.Services)
            {
                if (!(service is IActorManager manager))
                    continue;

                var configuration = manager.ActorManagerConfiguration;
                var duration = immediate ? 0f : configuration.DefaultDuration;
                var tween = new Tween(duration, configuration.DefaultEasing);

                using (manager.RentActors(out var actors))
                    foreach (var actor in actors)
                        if (actor.Visible)
                            hidings.Add(actor.ChangeVisibility(false, tween));
            }

            foreach (var hiding in hidings)
                await hiding;
        }
    }
}
