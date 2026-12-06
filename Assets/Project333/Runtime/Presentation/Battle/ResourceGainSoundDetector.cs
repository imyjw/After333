using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Presentation.Battle
{
    /// <summary>
    /// Compares successive presented battle states and reports when the local player
    /// gained mana, qi, power or battle gold. Opponent gains are ignored.
    /// The first state of a battle only sets the baseline.
    /// </summary>
    public sealed class ResourceGainSoundDetector
    {
        private bool _hasBaseline;
        private int _turnNumber;
        private int _mana, _qi, _power, _gold;

        public bool Observe(BattleState battleState)
        {
            var resources = battleState?.Player?.Resources;
            if (resources == null)
            {
                _hasBaseline = false;
                return false;
            }

            var gained = _hasBaseline &&
                         battleState.TurnNumber >= _turnNumber &&
                         HasGain(resources);

            _hasBaseline = true;
            _turnNumber = battleState.TurnNumber;
            _mana = resources.Mana;
            _qi = resources.Qi;
            _power = resources.Power;
            _gold = resources.Gold;
            return gained;
        }

        public void Reset() => _hasBaseline = false;

        private bool HasGain(ResourceSet current) =>
            current.Mana > _mana || current.Qi > _qi || current.Power > _power || current.Gold > _gold;
    }
}
