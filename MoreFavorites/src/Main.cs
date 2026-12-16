using System;
using Destrospean.Utils;
using Destrospean.Utils.MoreFavorites;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Electronics;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.CAS;

namespace Destrospean.MoreFavorites
{
    public class Main
    {
        [Tunable]
        protected static bool kInstantiator;

        static Main()
        {
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetFavoriteFood));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetFavoriteFoodName), nameof(CASCharacter.GetFavoriteFood));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetFavoriteFoodPngName));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetFavoriteFoodSmallIcon));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetFavoriteMusic));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetFavoriteMusicName), nameof(CASCharacter.GetFavoriteMusic));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetFavoriteMusicPngName));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetFavoriteMusicSmallIcon));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetInstalledFavoriteFoodList));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetInstalledFavoriteMusicList));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.GetMusicIcon));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.OnFavoritesVisibilityChange));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.PopulateFavoritesGrid));
            CommonUtils.ReplaceMethod<CASCharacter, Replacements>(nameof(CASCharacter.RandomizeAllFavorites));
            CommonUtils.ReplaceMethod<CASLogic, Replacements>(nameof(CASLogic.ChangeFavoriteFoodToVegetarian));
            CommonUtils.ReplaceMethod<CASLogic, Replacements>(nameof(CASLogic.GetRecipe));
            CommonUtils.ReplaceMethod<ChangeFavoritesDialog, Replacements.ChangeFavoritesDialogPatch>(nameof(ChangeFavoritesDialog.OnFavoritesVisibilityChange));
            CommonUtils.ReplaceMethod<ChangeFavoritesDialog, Replacements.ChangeFavoritesDialogPatch>(nameof(ChangeFavoritesDialog.PopulateFavoritesGrid));
            CommonUtils.ReplaceMethod<ChangeFavoritesDialog, Replacements.ChangeFavoritesDialogPatch>(nameof(ChangeFavoritesDialog.RandomizeAllFavorites));
            CommonUtils.ReplaceMethod<EatHeldFood, Replacements.EatHeldFoodPatch>(nameof(EatHeldFood.Run));
            CommonUtils.ReplaceMethod<FutureBar, Replacements>(nameof(FutureBar.AddDrinkEffects));
            CommonUtils.ReplaceMethod<FutureBar, Replacements>(nameof(FutureBar.CreateDrinkList));
            CommonUtils.ReplaceMethod<FutureBar.OrderDrinks, Replacements.OrderDrinksPatch>(nameof(FutureBar.OrderDrinks.Run));
            CommonUtils.ReplaceMethod<SimDescription, Replacements>(nameof(SimDescription.RandomizeFavoriteMusic));
            CommonUtils.ReplaceMethod<SimDescription, Replacements>(nameof(SimDescription.RandomizePreferences));
            CommonUtils.ReplaceMethod<Stereo, Replacements.StereoPatch>(nameof(Stereo.AddEnjoyingMusicCallback));
            CommonUtils.ReplaceMethod<StereoStationData, Replacements>(nameof(StereoStationData.GetStationName));
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                switch (assembly.GetName().Name)
                {
                    case "icarusallsorts.EatHeldFoodOverride":
                        CommonUtils.ReplaceMethod(assembly.GetType("Sims3.Gameplay.Objects.CookingObjects.icarusallsorts.EatHeldFoodOverride").GetMethod("Run"), typeof(Replacements.EatHeldFoodPatch).GetMethod(nameof(Replacements.EatHeldFoodPatch.Run_IcarusAllSortsOverride)));
                        break;
                    case "NRaasMasterControllerCheats":
                        NRaasMasterControllerIntegration.Init();
                        break;
                }
            }
            LoadSaveManager.ObjectGroupsPreLoad += FavoritesUtils.InitFavorites;
        }
    }
}
