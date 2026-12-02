using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Online_Course_Enrollment_System_Properties.Domain;
using Online_Course_Enrollment_System_Properties.Tests.Arbitraries;

namespace Online_Course_Enrollment_System_Properties.Tests.Properties
{
    public class ServiceProperties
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

        // Виняток · Збереження null у репозиторій
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Repository_save_null_throws_argument_null_exception()
        {
            var repo = new EnrollmentRepository();

            Action act = () => repo.Save(null!);

            act.Should().Throw<ArgumentNullException>();
        }

        // Репозиторій: збереження перезаписує курс з тим самим Id
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Repository_save_overwrites_existing_course_by_id(Course first, Course second)
        {
            var repo = new EnrollmentRepository();
            var initial = CloneCourse(first);
            var replacement = new Course(first.Id, second.Capacity);

            repo.Save(initial);
            repo.Save(replacement);

            var loaded = repo.Get(first.Id);
            loaded.Should().BeSameAs(replacement);
            loaded.Capacity.Should().Be(second.Capacity);
            repo.All().Should().HaveCount(1);
        }

        // Виняток · Отримання неіснуючого курсу
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Repository_get_missing_course_throws_key_not_found_exception(Course course)
        {
            var repo = new EnrollmentRepository();

            Action act = () => repo.Get(course.Id);

            act.Should().Throw<KeyNotFoundException>();
        }

        // P8 · Без винятків
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Service_create_course_creates_and_stores_course(Course course)
        {
            var repo = new EnrollmentRepository();
            var service = new EnrollmentService(repo);

            var created = service.CreateCourse(course.Id, course.Capacity);

            repo.Exists(course.Id).Should().BeTrue();
            repo.Get(course.Id).Should().BeSameAs(created);
            created.Capacity.Should().Be(course.Capacity);
        }

        // Виняток · Повторне створення курсу з тим самим Id
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Service_create_duplicate_course_throws_invalid_operation_exception(Course course)
        {
            var repo = new EnrollmentRepository();
            var service = new EnrollmentService(repo);
            service.CreateCourse(course.Id, course.Capacity);

            Action act = () => service.CreateCourse(course.Id, course.Capacity);

            act.Should().Throw<InvalidOperationException>();
        }

        // P5 · Оракул
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property Service_enroll_matches_direct_course_enroll(Course course, Student student)
        {
            var direct = CloneCourse(course);
            var stored = CloneCourse(course);

            var repo = new EnrollmentRepository();
            repo.Save(stored);
            var service = new EnrollmentService(repo);

            bool directResult = direct.Enroll(new Student(student.Id));
            bool serviceResult = service.Enroll(stored.Id, new Student(student.Id));
            var fromRepo = repo.Get(stored.Id);

            bool ok = directResult == serviceResult
                      && direct.Students.Count == fromRepo.Students.Count
                      && direct.IsEnrolled(student.Id) == fromRepo.IsEnrolled(student.Id);

            return ok.ToProperty();
        }

        // Виняток · Прокидання винятків сервісом
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Service_enroll_and_unenroll_propagate_domain_exceptions(Course course, Student student)
        {
            var repo = new EnrollmentRepository();
            var service = new EnrollmentService(repo);

            Action enrollMissingCourse = () => service.Enroll(course.Id, student);
            enrollMissingCourse.Should().Throw<KeyNotFoundException>();

            Action unenrollMissingCourse = () => service.Unenroll(course.Id, student.Id);
            unenrollMissingCourse.Should().Throw<KeyNotFoundException>();

            service.CreateCourse(course.Id, course.Capacity);

            Action enrollNullStudent = () => service.Enroll(course.Id, null!);
            enrollNullStudent.Should().Throw<ArgumentNullException>();

            Action unenrollMissingStudent = () => service.Unenroll(course.Id, student.Id);
            unenrollMissingStudent.Should().Throw<InvalidOperationException>();
        }
    }
}