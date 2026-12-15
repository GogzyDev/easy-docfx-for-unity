---
uid: lanternfall-adding-items
---

# Adding items

1. In the Project window, open `Content/Items` and choose **Create > Lanternfall > Item**
   (or **Weapon** for something the player can attack with).
2. Set a unique **Id**. It's stored in save files, so don't change it once the item has shipped.
3. Fill in the **Display Name**, **Description** and **Icon**, and set the **Max Stack** and **Rarity**.
4. To make it craftable, create a **Crafting Recipe** that lists it as the result.

| Rarity | Name colour | Where it drops |
| --- | --- | --- |
| Common | White | Anywhere |
| Uncommon | Green | Chests, normal enemies |
| Rare | Blue | Elite enemies |
| Relic | Gold | Zone bosses only |

See <xref:Lanternfall.Items.ItemDefinition> and <xref:Lanternfall.Items.CraftingRecipe> for every field.
