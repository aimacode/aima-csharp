namespace aima.core.util
{
    /**
     * The data files of aima-data, a submodule of this repository, which the
     * build copies to the aima-data directory next to the assemblies.
     *
     * @author Donato Meoli
     */
    public static class AimaData
    {
        /**
         * @param names
         *            the path of the file relative to aima-data, e.g.
         *            "EN-text", "flatland.txt".
         * @return the full path of the file.
         */
        public static string path(params string[] names)
        {
            return Path.Combine(new[] { AppContext.BaseDirectory, "aima-data" }.Concat(names).ToArray());
        }

        /** Returns the lines of the file. */
        public static string[] readLines(params string[] names)
        {
            return File.ReadAllLines(path(names));
        }

        /** Returns the text of the file. */
        public static string readText(params string[] names)
        {
            return File.ReadAllText(path(names));
        }
    }
}
