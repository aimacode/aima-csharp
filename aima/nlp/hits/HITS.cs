using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace aima.core.nlp.hits
{
    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Section 22.3.
     * <br>
     * <br>
     * A web page for HITS: its address, the addresses of the pages that link
     * to it and of those it links to, and its hub and authority scores.
     *
     * @author Donato Meoli
     */
    public class Page
    {
        private readonly String address;
        public List<String> inlinks;
        public List<String> outlinks;
        public double hub;
        public double authority;

        public Page(String address, List<String> inlinks = null, List<String> outlinks = null, double hub = 0,
            double authority = 0)
        {
            this.address = address;
            this.inlinks = inlinks;
            this.outlinks = outlinks;
            this.hub = hub;
            this.authority = authority;
        }

        public String getAddress()
        {
            return address;
        }

        public override bool Equals(object o)
        {
            if (this == o)
            {
                return true;
            }
            if (o == null || GetType() != o.GetType())
            {
                return false;
            }
            return address == ((Page)o).address;
        }

        public override int GetHashCode()
        {
            return address.GetHashCode();
        }

        public override String ToString()
        {
            return "Page(" + address + ", hub = " + hub + ", authority = " + authority + ")";
        }
    }

    /**
     * Artificial Intelligence A Modern Approach (3rd Edition): Figure 22.1,
     * page 872.<br>
     * <br>
     * <pre>
     * function HITS(query) returns pages with hub and authority numbers
     *   pages &larr; EXPAND-PAGES(RELEVANT-PAGES(query))
     *   for each p in pages do
     *     p.AUTHORITY &larr; 1
     *     p.HUB &larr; 1
     *   repeat until convergence do
     *     for each p in pages do
     *       p.AUTHORITY &larr; &Sigma;<sub>i</sub> INLINK<sub>i</sub>(p).HUB
     *       p.HUB &larr; &Sigma;<sub>i</sub> OUTLINK<sub>i</sub>(p).AUTHORITY
     *     NORMALIZE(pages)
     *   return pages
     * </pre>
     * The HITS algorithm for computing hubs and authorities with respect to a
     * query, over an index of pages and their contents (the pages are given,
     * not downloaded). The relevant pages are those that contain all the
     * words of the query; NORMALIZE divides the scores by the square root of
     * the sum of their squares; convergence is reached when the average change
     * of the hub and authority scores falls below 0.01.
     *
     * @author Donato Meoli
     */
    public class HITS
    {
        private static readonly Regex HREF = new Regex("href=['\"]?([^'\" >]+)");

        private readonly Dictionary<String, Page> pagesIndex;
        private readonly Dictionary<String, String> pagesContent;
        private readonly List<String> addresses;

        /**
         * @param pagesIndex
         *            the pages, by address, in the order of the index.
         * @param pagesContent
         *            the HTML content of each page.
         */
        public HITS(List<Page> pagesIndex, Dictionary<String, String> pagesContent)
        {
            this.addresses = pagesIndex.Select(p => p.getAddress()).ToList();
            this.pagesIndex = pagesIndex.ToDictionary(p => p.getAddress(), p => p);
            this.pagesContent = pagesContent;
        }

        public List<Page> run(String query)
        {
            Dictionary<String, Page> pages = expandPages(relevantPages(query));
            foreach (Page p in pages.Values)
            {
                p.authority = 1;
                p.hub = 1;
            }
            ConvergenceDetector convergence = new ConvergenceDetector(this, pages.Values);
            while (!convergence.detect())
            {
                Dictionary<String, double> authority = pages.ToDictionary(p => p.Key, p => p.Value.authority);
                Dictionary<String, double> hub = pages.ToDictionary(p => p.Key, p => p.Value.hub);
                foreach (Page p in pages.Values)
                {
                    p.authority = getInLinks(p).Sum(x => hub.GetValueOrDefault(x));
                    p.hub = getOutLinks(p).Sum(x => authority.GetValueOrDefault(x));
                }
                normalize(pages.Values);
            }
            return pages.Values.ToList();
        }

        /**
         * @return the pages whose content contains all the words of the query
         *         (ignoring case).
         */
        public Dictionary<String, Page> relevantPages(String query)
        {
            Dictionary<String, Page> relevant = new Dictionary<String, Page>();
            String[] words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (String addr in addresses)
            {
                String content = (pagesContent.GetValueOrDefault(addr) ?? "").ToLowerInvariant();
                if (words.All(w => content.Contains(w.ToLowerInvariant())))
                {
                    relevant[addr] = pagesIndex.GetValueOrDefault(addr);
                }
            }
            return relevant;
        }

        /**
         * @return the pages with every page that links to or is linked from
         *         one of them.
         */
        public Dictionary<String, Page> expandPages(Dictionary<String, Page> pages)
        {
            Dictionary<String, Page> expanded = new Dictionary<String, Page>();
            foreach (KeyValuePair<String, Page> p in pages)
            {
                expanded[p.Key] = p.Value;
                foreach (String link in (p.Value.inlinks ?? new List<String>()).Concat(p.Value.outlinks ?? new List<String>()))
                {
                    if (!expanded.ContainsKey(link) && pagesIndex.TryGetValue(link, out Page linked))
                    {
                        expanded[link] = linked;
                    }
                }
            }
            return expanded;
        }

        /**
         * @return the addresses of the indexed pages that link to the page.
         */
        public List<String> determineInlinks(Page page)
        {
            return addresses.Where(addr => addr != page.getAddress()
                && (pagesIndex.GetValueOrDefault(addr).outlinks ?? new List<String>()).Contains(page.getAddress())).ToList();
        }

        /**
         * @return the links of the content of the page, transformed by the
         *         handler if there is one.
         */
        public List<String> findOutlinks(Page page, Func<List<String>, List<String>> handleUrls = null)
        {
            List<String> urls = HREF.Matches(pagesContent.GetValueOrDefault(page.getAddress()) ?? "")
                .Select(m => m.Groups[1].Value).ToList();
            return handleUrls == null ? urls : handleUrls(urls);
        }

        /**
         * @return the relative links of Wikipedia, as full addresses.
         */
        public static List<String> onlyWikipediaUrls(List<String> urls)
        {
            return urls.Where(u => u.StartsWith("/wiki/")).Select(u => "https://en.wikipedia.org" + u).ToList();
        }

        /**
         * @return the indexed pages that link to the page, in the order of the
         *         index.
         */
        public List<String> getInLinks(Page page)
        {
            if (page.inlinks == null || page.inlinks.Count == 0)
            {
                page.inlinks = determineInlinks(page);
            }
            return addresses.Where(addr => page.inlinks.Contains(addr)).ToList();
        }

        /**
         * @return the indexed pages the page links to, in the order of the
         *         index.
         */
        public List<String> getOutLinks(Page page)
        {
            if (page.outlinks == null || page.outlinks.Count == 0)
            {
                page.outlinks = findOutlinks(page);
            }
            return addresses.Where(addr => page.outlinks.Contains(addr)).ToList();
        }

        /**
         * Divides the hub and the authority scores by the square root of the
         * sum of their squares; scores that are all 0, as those of pages
         * without links among them, are left as they are.
         */
        public static void normalize(IEnumerable<Page> pages)
        {
            List<Page> list = pages.ToList();
            double hubs = Math.Sqrt(list.Sum(p => p.hub * p.hub));
            double authorities = Math.Sqrt(list.Sum(p => p.authority * p.authority));
            foreach (Page p in list)
            {
                if (hubs > 0)
                {
                    p.hub /= hubs;
                }
                if (authorities > 0)
                {
                    p.authority /= authorities;
                }
            }
        }

        public Dictionary<String, Page> getPagesIndex()
        {
            return pagesIndex;
        }

        /**
         * Detects when the hub and authority scores of the pages (all the
         * indexed pages by default) no longer change: the average change of
         * both, since the last call, is below 0.01.
         */
        public class ConvergenceDetector
        {
            private readonly List<Page> pages;
            private List<double> hubHistory;
            private List<double> authHistory;

            public ConvergenceDetector(HITS hits, IEnumerable<Page> pages = null)
            {
                this.pages = (pages ?? hits.addresses.Select(a => hits.pagesIndex.GetValueOrDefault(a))).ToList();
            }

            public bool detect()
            {
                List<double> hubs = pages.Select(p => p.hub).ToList();
                List<double> auths = pages.Select(p => p.authority).ToList();
                // no pages, no scores to change
                if (hubs.Count == 0)
                {
                    return true;
                }
                bool converged = false;
                if (hubHistory != null)
                {
                    double deltaHub = hubs.Zip(hubHistory, (x, y) => Math.Abs(x - y)).Sum() / hubs.Count;
                    double deltaAuth = auths.Zip(authHistory, (x, y) => Math.Abs(x - y)).Sum() / auths.Count;
                    converged = deltaHub < 0.01 && deltaAuth < 0.01;
                }
                if (!converged)
                {
                    hubHistory = hubs;
                    authHistory = auths;
                }
                return converged;
            }
        }

        public override String ToString()
        {
            return "HITS(" + addresses.Count + " pages)";
        }
    }
}
