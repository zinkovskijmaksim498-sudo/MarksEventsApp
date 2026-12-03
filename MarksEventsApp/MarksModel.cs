using System.Collections.ObjectModel;

namespace MarksEventsApp
{
    public sealed class MarksChangedEventArgs(int studentId, double? previousAverage, double? newAverage, DateTime time) : EventArgs
    {
        public int StudentId { get; } = studentId;
        public double? PreviousAverage { get; } = previousAverage;
        public double? NewAverage { get; } = newAverage;
        public DateTime Time { get; } = time;
    }

    public class Student(int id, string name)
    {
        private List<int> _marks = new();

        public int Id { get; } = id;
        public string Name { get; } = name;
        public IReadOnlyList<int> Marks => _marks.AsReadOnly();
        public double? Average => _marks.Count == 0 ? null : _marks.Average();

        public event EventHandler<MarksChangedEventArgs>? MarksChanged;

        public void SetMarks(IEnumerable<int> marks)
        {
            List<int> updated = marks.ToList();
            if (updated.Any(m => m is < 1 or > 5)) throw new ArgumentOutOfRangeException(nameof(marks), "Оцінка від 1 до 5.");
            if (updated.SequenceEqual(_marks)) return;

            double? previous = Average;
            _marks = updated;
            OnMarksChanged(new MarksChangedEventArgs(Id, previous, Average, DateTime.Now));
        }

        public void AddMark(int mark) => SetMarks(_marks.Append(mark));

        protected virtual void OnMarksChanged(MarksChangedEventArgs e) => MarksChanged?.Invoke(this, e);
    }

    public sealed class DeanOfficeNotifier
    {
        private const double WarningThreshold = 3;

        public ObservableCollection<string> Warnings { get; } = new();

        public void Subscribe(Student student) => student.MarksChanged += Handle;
        public void Unsubscribe(Student student) => student.MarksChanged -= Handle;

        private void Handle(object? sender, MarksChangedEventArgs e)
        {
            if (sender is not Student student || e.NewAverage is not < WarningThreshold) return;
            Warnings.Add($"{e.Time:HH:mm:ss} Увага: студент {student.Name} (id {e.StudentId}) має середній бал {e.NewAverage:0.00}.");
        }
    }

    public sealed record LogEntry(DateTime Time, int StudentId, double? PreviousAverage, double? NewAverage);

    public sealed class Logger
    {
        public ObservableCollection<LogEntry> Entries { get; } = new();

        public void Subscribe(Student student) => student.MarksChanged += Handle;
        public void Unsubscribe(Student student) => student.MarksChanged -= Handle;

        private void Handle(object? sender, MarksChangedEventArgs e) =>
            Entries.Add(new LogEntry(e.Time, e.StudentId, e.PreviousAverage, e.NewAverage));
    }
}
