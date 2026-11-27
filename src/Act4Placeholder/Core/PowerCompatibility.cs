using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
namespace Act4Placeholder;
internal static class PowerCompatibility
{
 internal static async Task SetAmount<T>(Creature target, decimal amount, Creature? applier, CardModel? source, bool silent = false) where T : PowerModel
 {
  var context = new BlockingPlayerChoiceContext();
  var existing = target.GetPower<T>();
  if (existing != null) await PowerCmd.ModifyAmount(context, existing, amount - existing.Amount, applier, source, silent);
  else if (amount != 0) await PowerCmd.Apply<T>(context, target, amount, applier, source, silent);
 }
}
