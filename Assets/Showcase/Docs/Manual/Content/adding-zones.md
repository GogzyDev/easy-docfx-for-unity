# Adding zones

1. Create the zone's scenes under `Scenes/Zones/<ZoneName>/`. The first scene must contain the zone's lighting.
2. Choose **Create > Lanternfall > Zone** and list the scenes in order.
3. Set **Darkness**: `1` is normal, the Sunken Mines use `1.8`.
4. Place at least one <xref:Lanternfall.World.Shrine> near the entrance, so the player has a checkpoint.
5. Add the zone to the world map asset and to the build settings.

The <xref:Lanternfall.World.ZoneLoader> loads it additively and raises
<xref:Lanternfall.GameEvents.ZoneEntered> once every scene is ready.
