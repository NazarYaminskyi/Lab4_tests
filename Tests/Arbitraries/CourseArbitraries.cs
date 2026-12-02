using FsCheck;
using FsCheck.Fluent;
using Online_Course_Enrollment_System_Properties.Domain;

namespace Online_Course_Enrollment_System_Properties.Tests.Arbitraries
{
    // Зразки з проєкту лекції: FuelTankGen (залежні значення), VehicleGen (генератор з генератора).
    public static class CourseArbitraries
    {
        // Student: Id — непорожній рядок, напр. Gen.Choose(1, 20).Select(n => $"S{n}").
        // Невеликий діапазон робить збіги Id частими — це корисно для правила
        // «один студент не записується двічі».
        public static Arbitrary<Student> Student()
        {
            var idGen = Gen.Choose(1, 20).Select(n => $"S{n}");
            var gen = from id in idGen
                      select new Domain.Student(id);

            return Arb.From(gen);
        }

        // Course: Id — непорожній рядок, Capacity >= 1. Включіть граничний випадок Capacity = 1.
        public static Arbitrary<Course> Course()
        {
            var idGen = Gen.Choose(1, 15).Select(n => $"C{n}");
            var capacityGen = Gen.Frequency(
                (1, Gen.Constant(1)),
                (4, Gen.Choose(2, 30))
            );

            var gen = from id in idGen
                      from capacity in capacityGen
                      select new Domain.Course(id, capacity);

            return Arb.From(gen);
        }
    }
}