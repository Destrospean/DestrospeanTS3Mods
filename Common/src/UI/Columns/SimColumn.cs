using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.UI;
using ObjectPickerDialog = Destrospean.UI.Dialogs.ObjectPickerDialog;

namespace Destrospean.UI.Columns
{
    public class SimColumn : ObjectPickerDialog.CommonHeaderInfo<SimDescription>
    {
        public SimColumn(string localizationPath, int width = 440) : base(localizationPath + "/Headers/Sim:Text", localizationPath + "/Headers/Sim:Tooltip", width)
        {
        }

        public override ObjectPicker.ColumnInfo GetValue(SimDescription simDescription)
        {
            return new ObjectPicker.ThumbAndTextColumn(simDescription.GetEverydayThumbnail(ThumbnailSize.ExtraLarge), simDescription.FullName);
        }
    }
}
