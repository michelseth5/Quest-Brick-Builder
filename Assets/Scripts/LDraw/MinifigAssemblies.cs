namespace LDrawImport
{
    /// <summary>
    /// One entry point for expanding minifig assemblies from a Rebrickable inventory row:
    /// torso assemblies first, then hips-and-legs assemblies.
    /// </summary>
    public static class MinifigAssemblies
    {
        public static AssemblyExpansion Expand(string partNumber, string resolvedId,
                                               int colorCode, int quantity)
        {
            AssemblyExpansion torso = MinifigTorso.Expand(partNumber, resolvedId, colorCode, quantity);
            return torso.Expanded
                ? torso
                : MinifigLegs.Expand(partNumber, resolvedId, colorCode, quantity);
        }
    }
}
