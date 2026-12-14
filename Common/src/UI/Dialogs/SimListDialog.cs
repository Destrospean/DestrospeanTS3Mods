using System;
using System.Collections.Generic;
using Destrospean.UI.Columns;
using Sims3.Gameplay.CAS;
using Sims3.UI;

namespace Destrospean.UI.Dialogs
{
    public static class SimListDialog
    {
        public static bool ShowSimListDialog(out SimDescription[] selectedSims, Predicate<SimDescription> predicate = null, string title = null, string entryKey = null)
        {
            var selectedSimList = ObjectPickerDialog.Show(title ?? Responder.Instance.LocalizationModel.LocalizeString(entryKey + ":Title"), new List<ObjectPicker.TabInfo>
                {
                    new ObjectPicker.TabInfo("shop_all_r2", Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/ObjectPicker:All"), Household.EverySimDescription().FindAll(x => predicate?.Invoke(x) ?? true).ConvertAll(x => new ObjectPicker.RowInfo(x, new List<ObjectPicker.ColumnInfo>())))
                }, new List<ObjectPickerDialog.CommonHeaderInfo<SimDescription>>
                {
                    new SimColumn(entryKey),
                }, int.MaxValue, out var confirmed, out _);
            if (confirmed)
            {
                selectedSims = selectedSimList.ToArray();
                return true;
            }
            selectedSims = null;
            return false;
        }
    }
}
