using System.Collections.ObjectModel;
using System.Windows.Input;

namespace MarksEventsApp
{
    public sealed class StudentItem : ObservableObject
    {
        public StudentItem(Student student)
        {
            Student = student;
            student.MarksChanged += (_, _) => OnPropertyChanged(nameof(Description));
        }

        public Student Student { get; }

        public string Description =>
            $"{Student.Id}. {Student.Name}: [{string.Join(" ", Student.Marks)}] середній {Student.Average?.ToString("0.00") ?? "—"}";
    }

    public sealed class MainViewModel : ValidatableObject
    {
        private readonly DeanOfficeNotifier _dean = new();
        private readonly Logger _logger = new();
        private bool _deanEnabled, _loggerEnabled;
        private string _name = "", _mark = "5";
        private StudentItem? _selected;

        public MainViewModel()
        {
            AddStudentCommand = new RelayCommand(AddStudent);
            AddMarkCommand = new RelayCommand(AddMark, () => Selected != null);
            RemoveMarkCommand = new RelayCommand(
                () => Selected!.Student.SetMarks(Selected.Student.Marks.SkipLast(1)),
                () => Selected?.Student.Marks.Count > 0);

            DeanEnabled = true;
            LoggerEnabled = true;
            Add("Іваненко Олена");
            Add("Петренко Андрій");
            Selected = Students[0];
        }

        public ObservableCollection<StudentItem> Students { get; } = new();
        public ObservableCollection<string> Warnings => _dean.Warnings;
        public ObservableCollection<LogEntry> Log => _logger.Entries;

        public string Name { get => _name; set => Set(ref _name, value); }
        public string Mark { get => _mark; set => Set(ref _mark, value); }
        public StudentItem? Selected { get => _selected; set => Set(ref _selected, value); }

        public bool DeanEnabled
        {
            get => _deanEnabled;
            set
            {
                if (!Set(ref _deanEnabled, value)) return;
                foreach (var item in Students)
                    if (value) _dean.Subscribe(item.Student); else _dean.Unsubscribe(item.Student);
            }
        }

        public bool LoggerEnabled
        {
            get => _loggerEnabled;
            set
            {
                if (!Set(ref _loggerEnabled, value)) return;
                foreach (var item in Students)
                    if (value) _logger.Subscribe(item.Student); else _logger.Unsubscribe(item.Student);
            }
        }

        public ICommand AddStudentCommand { get; }
        public ICommand AddMarkCommand { get; }
        public ICommand RemoveMarkCommand { get; }

        private void Add(string name)
        {
            var student = new Student(Students.Count + 1, name);
            if (DeanEnabled) _dean.Subscribe(student);
            if (LoggerEnabled) _logger.Subscribe(student);
            Students.Add(new StudentItem(student));
        }

        private void AddStudent()
        {
            bool ok = !string.IsNullOrWhiteSpace(Name);
            SetError(nameof(Name), ok ? null : "Введіть ім'я");
            if (!ok) return;
            Add(Name.Trim());
            Name = "";
        }

        private void AddMark()
        {
            bool ok = int.TryParse(Mark, out int mark) && mark is >= 1 and <= 5;
            SetError(nameof(Mark), ok ? null : "Ціле від 1 до 5");
            if (ok) Selected!.Student.AddMark(mark);
        }
    }
}
