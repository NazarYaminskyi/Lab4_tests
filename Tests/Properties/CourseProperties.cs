using System;
using System.Linq;
using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Online_Course_Enrollment_System_Properties.Domain;
using Online_Course_Enrollment_System_Properties.Tests.Arbitraries;

namespace Online_Course_Enrollment_System_Properties.Tests.Properties
{
    public class CourseProperties
    {
        private static Course CloneCourse(Course source)
        {
            var copy = new Course(source.Id, source.Capacity);
            foreach (var student in source.Students)
            {
                copy.Enroll(new Student(student.Id));
            }
            return copy;
        }

        // Виняток · Невалідний Id студента
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Student_constructor_with_null_empty_or_whitespace_id_throws_argument_exception()
        {
            var invalidIds = Gen.Elements<string?>(null, "", " ", "   ", "\t", "\n");

            Prop.ForAll(
                Arb.From(invalidIds),
                badId =>
                {
                    Action act = () => _ = new Student(badId!);
                    act.Should().Throw<ArgumentException>();
                }).QuickCheckThrowOnFailure();
        }

        // Властивість (рівність і геш-код)
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property Student_equality_and_hashcode_are_determined_by_id(Student student)
        {
            var s1 = new Student(student.Id);
            var s2 = new Student(student.Id);

            bool ok = s1.Equals(s2)
                      && s2.Equals(s1)
                      && s1.GetHashCode() == s2.GetHashCode();

            return ok.ToProperty();
        }

        // Виняток · Невалідний Id курсу
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Course_ctor_with_invalid_id_throws_argument_exception(Course validCourse)
        {
            var invalidIds = Gen.Elements<string?>(null, "", " ", "   ", "\t");

            Prop.ForAll(
                Arb.From(invalidIds),
                badId =>
                {
                    Action act = () => _ = new Course(badId!, validCourse.Capacity);
                    act.Should().Throw<ArgumentException>();
                }).QuickCheckThrowOnFailure();
        }

        // Виняток · Недодатна місткість курсу
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Course_ctor_with_non_positive_capacity_throws_argument_exception(Course validCourse)
        {
            var nonPositiveCapacities = Gen.OneOf(Gen.Constant(0), Gen.Choose(-100, -1));

            Prop.ForAll(
                Arb.From(nonPositiveCapacities),
                badCapacity =>
                {
                    Action act = () => _ = new Course(validCourse.Id, badCapacity);
                    act.Should().Throw<ArgumentException>();
                }).QuickCheckThrowOnFailure();
        }

        // P2 · Інваріант
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property Course_free_seats_and_is_full_invariant(Course course, Student[] students)
        {
            var c = CloneCourse(course);
            foreach (var s in students ?? Array.Empty<Student>())
            {
                c.Enroll(new Student(s.Id));
            }

            bool boundsOk = c.Students.Count >= 0 && c.Students.Count <= c.Capacity;
            bool freeSeatsOk = c.FreeSeats == c.Capacity - c.Students.Count && c.FreeSeats >= 0;
            bool fullOk = c.IsFull == (c.Students.Count >= c.Capacity);

            return (boundsOk && freeSeatsOk && fullOk).ToProperty();
        }

        // Виняток · Enroll з null
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Course_enroll_null_student_throws_argument_null_exception(Course course)
        {
            var c = CloneCourse(course);

            Action act = () => c.Enroll(null!);

            act.Should().Throw<ArgumentNullException>();
        }

        // Enroll / Unenroll: не змінюють стан курсу, якщо студент уже записаний або курс повний
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property Course_enroll_returns_false_without_state_change_when_duplicate_or_full(
            Course course, Student student, bool fillToFull)
        {
            var c = CloneCourse(course);
            var candidate = new Student(student.Id);

            if (fillToFull)
            {
                for (int i = 0; i < c.Capacity; i++)
                {
                    c.Enroll(new Student($"seed_{i}"));
                }
            }
            else if (!c.IsFull)
            {
                c.Enroll(new Student(candidate.Id));
            }

            bool applicable = c.IsEnrolled(candidate.Id) || c.IsFull;
            bool ok = true;

            if (applicable)
            {
                int countBefore = c.Students.Count;
                int freeBefore = c.FreeSeats;

                bool result = c.Enroll(candidate);

                ok = !result
                    && c.Students.Count == countBefore
                    && c.FreeSeats == freeBefore;
            }

            return ok.When(applicable);
        }

        // P1 · Туди й назад
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property Course_enroll_and_unenroll_restore_state_when_applicable(
            Course course, Student student)
        {
            var c = CloneCourse(course);
            var candidate = new Student(student.Id);
            bool applicable = !c.IsFull && !c.IsEnrolled(candidate.Id);
            bool ok = true;

            if (applicable)
            {
                int countBefore = c.Students.Count;
                int freeBefore = c.FreeSeats;

                bool enrolled = c.Enroll(candidate);
                bool presentAfterEnroll = c.IsEnrolled(candidate.Id) && c.Students.Count == countBefore + 1;

                c.Unenroll(candidate.Id);
                bool restoredAfterUnenroll = !c.IsEnrolled(candidate.Id)
                                             && c.Students.Count == countBefore
                                             && c.FreeSeats == freeBefore;

                ok = enrolled && presentAfterEnroll && restoredAfterUnenroll;
            }

            return ok.When(applicable);
        }

        // Виняток · Unenroll відсутнього студента
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Course_unenroll_missing_student_throws_invalid_operation_exception(
            Course course, Student student)
        {
            var c = CloneCourse(course);
            if (c.IsEnrolled(student.Id))
            {
                c.Unenroll(student.Id);
            }

            Action act = () => c.Unenroll(student.Id);

            act.Should().Throw<InvalidOperationException>();
        }
    }
}