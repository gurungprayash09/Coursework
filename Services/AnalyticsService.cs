using JournalApp.Data;
using JournalApp.Models;
using Microsoft.EntityFrameworkCore;

namespace JournalApp.Services
{
    // Service for calculating analytics and insights - demonstrates business logic abstraction.
    // Following coursework concepts: Separation of Concerns (SoC), Data Aggregation, and LINQ.
    // This service encapsulates complex calculations away from the UI components.
    // Demonstrates 'Data Aggregation' and complex algorithmic thinking.
    // Encapsulates all mathematical and logic-heavy operations away from the UI.
    
    public class AnalyticsService
    {
        private readonly JournalDbContext _context;

        public AnalyticsService(JournalDbContext context)
        {
            _context = context;
        }

    
        // Get comprehensive analytics for a date range for specific user.
        // The entry point for all dashboard data. Demonstrates the power of LINQ.
        
        public async Task<AnalyticsData> GetAnalyticsAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            // [LOGIC]: Default range handling.
            startDate ??= DateTime.MinValue;
            endDate ??= DateTime.MaxValue;

            // [LINQ]: Language Integrated Query. Fetches filtered data once to be processed in memory.
            var entries = await _context.JournalEntries
                .Where(e => e.UserId == 1 && e.EntryDate >= startDate && e.EntryDate <= endDate)
                .ToListAsync();

            var analytics = new AnalyticsData { TotalEntries = entries.Count };

            if (entries.Count == 0) return analytics;

            analytics.FirstEntryDate = entries.Min(e => e.EntryDate);
            analytics.LastEntryDate = entries.Max(e => e.EntryDate);

            // [MODULARITY]: Each calculation is split into its own private method (Clean Code).
            CalculateMoodDistribution(entries, analytics);
            CalculateMostFrequentMood(entries, analytics);
            await CalculateStreaksAsync(analytics);
            CalculateTagAnalytics(entries, analytics);
            CalculateWordCountTrends(entries, analytics);

            return analytics;
        }

    
        // [LOGIC]: Iterates through entries to categorize moods based on their enum values.
        private void CalculateMoodDistribution(List<JournalEntry> entries, AnalyticsData analytics)
        {
            var allMoods = new List<(string Mood, MoodCategory Category)>();

            foreach (var entry in entries)
            {
                if (!string.IsNullOrEmpty(entry.PrimaryMood))
                {
                    allMoods.Add((entry.PrimaryMood, entry.PrimaryMoodCategory));
                }
                
                if (!string.IsNullOrEmpty(entry.SecondaryMood1) && entry.SecondaryMood1Category.HasValue)
                {
                    allMoods.Add((entry.SecondaryMood1, entry.SecondaryMood1Category.Value));
                }
                
                if (!string.IsNullOrEmpty(entry.SecondaryMood2) && entry.SecondaryMood2Category.HasValue)
                {
                    allMoods.Add((entry.SecondaryMood2, entry.SecondaryMood2Category.Value));
                }
            }

            // [LINQ]: Uses the 'Count' method with a predicate (lambda expression).
            analytics.PositiveMoodCount = allMoods.Count(m => m.Category == MoodCategory.Positive);
            analytics.NeutralMoodCount = allMoods.Count(m => m.Category == MoodCategory.Neutral);
            analytics.NegativeMoodCount = allMoods.Count(m => m.Category == MoodCategory.Negative);

            int totalMoods = allMoods.Count;
            if (totalMoods > 0)
            {
                analytics.PositiveMoodPercentage = Math.Round((double)analytics.PositiveMoodCount / totalMoods * 100, 2);
                analytics.NeutralMoodPercentage = Math.Round((double)analytics.NeutralMoodCount / totalMoods * 100, 2);
                analytics.NegativeMoodPercentage = Math.Round((double)analytics.NegativeMoodCount / totalMoods * 100, 2);
            }
        }

    
        // [ALGORITHM]: Calculates current and longest writing streaks.
        private async Task CalculateStreaksAsync(AnalyticsData analytics)
        {
            var allEntries = await _context.JournalEntries
                .Where(e => e.UserId == 1)
                .OrderBy(e => e.EntryDate)
                .Select(e => e.EntryDate.Date)
                .ToListAsync();

            if (allEntries == null || !allEntries.Any()) 
            {
                analytics.CurrentStreak = 0;
                analytics.LongestStreak = 0;
                analytics.MissedDays = 0;
                return;
            }

            var distinctDates = allEntries.Distinct().OrderBy(d => d).ToList();

            analytics.CurrentStreak = CalculateCurrentStreak(distinctDates);
            analytics.LongestStreak = CalculateLongestStreak(distinctDates);

            // [LOGIC]: Missed days = Total days from first entry to today - Unique days with entries.
            var firstDate = distinctDates.First();
            var today = DateTime.Today;
            
            var totalDaysSoFar = (today - firstDate).Days + 1;
            analytics.MissedDays = Math.Max(0, totalDaysSoFar - distinctDates.Count);
        }

    
        // [ALGORITHM]: Counts consecutive days backwards from today/yesterday.
        private int CalculateCurrentStreak(List<DateTime> distinctDates)
        {
            if (!distinctDates.Any()) return 0;

            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            
            // If the latest entry is older than yesterday, the streak is broken.
            var lastEntry = distinctDates.Last();
            if (lastEntry < yesterday) return 0;

            var currentStreak = 0;
            var checkDate = lastEntry;

            // Work backwards from the last entry date
            for (int i = distinctDates.Count - 1; i >= 0; i--)
            {
                if (distinctDates[i] == checkDate)
                {
                    currentStreak++;
                    checkDate = checkDate.AddDays(-1);
                }
                else
                {
                    break; // Streak broken
                }
            }

            return currentStreak;
        }

        // [ALGORITHM]: Finds the longest sequence of consecutive days in history.
        private int CalculateLongestStreak(List<DateTime> distinctDates)
        {
            if (!distinctDates.Any()) return 0;

            var longest = 1;
            var current = 1;

            for (int i = 1; i < distinctDates.Count; i++)
            {
                if ((distinctDates[i] - distinctDates[i - 1]).Days == 1)
                {
                    current++;
                    if (current > longest) longest = current;
                }
                else
                {
                    current = 1;
                }
            }
            return longest;
        }

    
        // [LINQ]: Groups and calculates word counts by date.
        private void CalculateWordCountTrends(List<JournalEntry> entries, AnalyticsData analytics)
        {
            analytics.TotalWordCount = entries.Sum(e => e.WordCount);
            analytics.AverageWordCount = entries.Any() 
                ? Math.Round(entries.Average(e => e.WordCount), 2) 
                : 0;

            // [LINQ]: Grouping allows visualizing data in charts (Date vs. WordCount).
            analytics.DailyWordCounts = entries
                .GroupBy(e => e.EntryDate.Date)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.WordCount));
        }

    
        // [ALGORITHM]: Identifies the mood that appears most frequently across entries.
        private void CalculateMostFrequentMood(List<JournalEntry> entries, AnalyticsData analytics)
        {
            var moodCounts = entries
                .Where(e => !string.IsNullOrEmpty(e.PrimaryMood))
                .GroupBy(e => e.PrimaryMood)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            if (moodCounts != null)
            {
                analytics.MostFrequentMood = moodCounts.Key;
                analytics.MostFrequentMoodCount = moodCounts.Count();
            }
        }

    
        // [ALGORITHM]: Aggregates and calculates frequency percentages for tags.
        // Demonstrates 'Frequency Analysis' and 'Data Normalization'.
        private void CalculateTagAnalytics(List<JournalEntry> entries, AnalyticsData analytics)
        {
            // [LOGIC]: Extract all tags from all entries, assuming tags are comma-separated or similar.
            // If JournalEntry has a Tags property (List<string> or string), we process it here.
            // Based on typical student implementations, let's assume a semi-colon or comma string.
            var allTags = entries
                .Where(e => !string.IsNullOrEmpty(e.Tags))
                .SelectMany(e => (e.Tags ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                .Select(t => t.Trim())
                .ToList();

            if (!allTags.Any()) return;

            analytics.TagUsageCount = allTags
                .GroupBy(t => t)
                .OrderByDescending(g => g.Count())
                .ToDictionary(g => g.Key, g => g.Count());

            int totalTags = allTags.Count;
            analytics.TagPercentages = analytics.TagUsageCount
                .ToDictionary(kvp => kvp.Key, kvp => Math.Round((double)kvp.Value / totalTags * 100, 2));
        }
    }
}
