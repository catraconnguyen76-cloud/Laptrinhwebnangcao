using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Models;

namespace PetCareHub.Api.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(PetCareDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        if (await db.Users.AnyAsync())
        {
            return;
        }

        var passwordHash = BCrypt.Net.BCrypt.HashPassword("Password123!");
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(DateTime.Today);

        // 1. Users (6 users)
        var admin = new User
        {
            FullName = "Đặng Thái Nguyên",
            Email = "admin@petcarehub.vn",
            Phone = "0901000001",
            PasswordHash = passwordHash,
            Role = "Admin",
            AvatarUrl = "/images/logo.svg",
            Specialization = "Quản trị hệ thống PetCare Hub",
            IsActive = true,
            CreatedAt = now.AddDays(-60)
        };

        var bsMinh = new User
        {
            FullName = "BS. Trần Đình Nguyên",
            Email = "bs.minh@petcarehub.vn",
            Phone = "0901000002",
            PasswordHash = passwordHash,
            Role = "Staff",
            AvatarUrl = "/images/staff-vet-1.jpg",
            Specialization = "Bác sĩ thú y - Nội khoa & Tiêm phòng",
            IsActive = true,
            CreatedAt = now.AddDays(-55)
        };

        var spaLan = new User
        {
            FullName = "Lê Thị Ngọc Lan",
            Email = "spa.lan@petcarehub.vn",
            Phone = "0901000003",
            PasswordHash = passwordHash,
            Role = "Staff",
            AvatarUrl = "/images/staff-groomer.jpg",
            Specialization = "Chuyên viên Grooming & Spa",
            IsActive = true,
            CreatedAt = now.AddDays(-50)
        };

        var bsHung = new User
        {
            FullName = "BS. Phạm Gia Hùng",
            Email = "bs.hung@petcarehub.vn",
            Phone = "0901000004",
            PasswordHash = passwordHash,
            Role = "Staff",
            AvatarUrl = "/images/staff-vet-2.jpg",
            Specialization = "Bác sĩ thú y - Ngoại khoa & Dinh dưỡng",
            IsActive = true,
            CreatedAt = now.AddDays(-45)
        };

        var khachHang = new User
        {
            FullName = "Đặng Thái Nguyên",
            Email = "khachhang@petcarehub.vn",
            Phone = "0909123456",
            PasswordHash = passwordHash,
            Role = "Customer",
            AvatarUrl = "/images/pet-corgi.jpg",
            IsActive = true,
            CreatedAt = now.AddDays(-30)
        };

        var hoaNguyen = new User
        {
            FullName = "Trần Đình Nguyên",
            Email = "hoa.nguyen@petcarehub.vn",
            Phone = "0909654321",
            PasswordHash = passwordHash,
            Role = "Customer",
            AvatarUrl = "/images/pet-poodle.jpg",
            IsActive = true,
            CreatedAt = now.AddDays(-25)
        };

        db.Users.AddRange(admin, bsMinh, spaLan, bsHung, khachHang, hoaNguyen);
        await db.SaveChangesAsync();

        // 2. ServiceCategories (5 categories)
        var catGrooming = new ServiceCategory
        {
            Name = "Tắm & Grooming",
            Slug = "tam-grooming",
            Description = "Tắm sạch, vệ sinh tai móng và cắt tỉa tạo kiểu chuyên nghiệp cho thú cưng.",
            IconName = "scissors",
            DisplayOrder = 1,
            IsActive = true
        };

        var catVet = new ServiceCategory
        {
            Name = "Khám & Điều trị Thú y",
            Slug = "kham-dieu-tri-thu-y",
            Description = "Khám tổng quát, chẩn đoán hình ảnh, điều trị nội ngoại khoa bởi bác sĩ thú y giàu kinh nghiệm.",
            IconName = "stethoscope",
            DisplayOrder = 2,
            IsActive = true
        };

        var catVaccine = new ServiceCategory
        {
            Name = "Tiêm phòng & Xét nghiệm",
            Slug = "tiem-phong-xet-nghiem",
            Description = "Tiêm phòng vaccine định kỳ, tẩy giun và xét nghiệm máu chuyên sâu.",
            IconName = "syringe",
            DisplayOrder = 3,
            IsActive = true
        };

        var catHotel = new ServiceCategory
        {
            Name = "Khách sạn Thú cưng",
            Slug = "khach-san-thu-cung",
            Description = "Phòng lưu trú sạch sẽ, điều hòa 24/7, camera theo dõi và chế độ ăn riêng biệt.",
            IconName = "home",
            DisplayOrder = 4,
            IsActive = true
        };

        var catSpa = new ServiceCategory
        {
            Name = "Spa & Huấn luyện",
            Slug = "spa-huan-luyen",
            Description = "Thư giãn spa thảo dược, massage phục hồi và huấn luyện kỹ năng cơ bản.",
            IconName = "sparkles",
            DisplayOrder = 5,
            IsActive = true
        };

        db.ServiceCategories.AddRange(catGrooming, catVet, catVaccine, catHotel, catSpa);
        await db.SaveChangesAsync();

        // 3. Services (12 services)
        var svc1 = new Service
        {
            CategoryId = catGrooming.Id,
            Name = "Tắm gội thảo dược & Vệ sinh cơ bản",
            Description = "Tắm sữa tắm thảo dược dịu nhẹ, sấy khô tạo phồng, vệ sinh tai, cắt dũa móng và vắt tuyến hôi.",
            Price = 180000,
            DurationMinutes = 45,
            PetTypeTarget = "All",
            ImageUrl = "/images/service-grooming.jpg",
            IsFeatured = true,
            IsActive = true,
            CreatedAt = now.AddDays(-40)
        };

        var svc2 = new Service
        {
            CategoryId = catGrooming.Id,
            Name = "Cắt tỉa lông tạo kiểu Salon",
            Description = "Tư vấn dáng lông phù hợp giống chó (Poodle, Corgi, Pomeranian), cắt tỉa tạo kiểu thẩm mỹ chuẩn salon.",
            Price = 350000,
            DurationMinutes = 90,
            PetTypeTarget = "Dog",
            ImageUrl = "/images/service-grooming.jpg",
            IsFeatured = true,
            IsActive = true,
            CreatedAt = now.AddDays(-40)
        };

        var svc3 = new Service
        {
            CategoryId = catGrooming.Id,
            Name = "Gói Grooming toàn diện cho Mèo",
            Description = "Tắm gội khử dầu thừa, chải rụng lông tơ, vệ sinh tai mắt và cắt móng nhẹ nhàng không gây stress.",
            Price = 320000,
            DurationMinutes = 75,
            PetTypeTarget = "Cat",
            ImageUrl = "/images/service-grooming.jpg",
            IsFeatured = false,
            IsActive = true,
            CreatedAt = now.AddDays(-39)
        };

        var svc4 = new Service
        {
            CategoryId = catVet.Id,
            Name = "Khám sức khỏe tổng quát định kỳ",
            Description = "Kiểm tra tim phổi, răng miệng, da lông, nhiệt độ, cân nặng và tư vấn dinh dưỡng toàn diện.",
            Price = 200000,
            DurationMinutes = 40,
            PetTypeTarget = "All",
            ImageUrl = "/images/service-vet.jpg",
            IsFeatured = true,
            IsActive = true,
            CreatedAt = now.AddDays(-38)
        };

        var svc5 = new Service
        {
            CategoryId = catVet.Id,
            Name = "Siêu âm & Chẩn đoán hình ảnh",
            Description = "Siêu âm ổ bụng, kiểm tra thai kỳ hoặc phát hiện sớm các vấn đề nội tạng với máy chuyên dụng.",
            Price = 450000,
            DurationMinutes = 60,
            PetTypeTarget = "All",
            ImageUrl = "/images/service-vet.jpg",
            IsFeatured = false,
            IsActive = true,
            CreatedAt = now.AddDays(-37)
        };

        var svc6 = new Service
        {
            CategoryId = catVet.Id,
            Name = "Cạo vôi răng & Chăm sóc nha khoa",
            Description = "Làm sạch mảng bám cao răng bằng sóng siêu âm, đánh bóng men răng và khử mùi hôi miệng.",
            Price = 650000,
            DurationMinutes = 90,
            PetTypeTarget = "All",
            ImageUrl = "/images/service-vet.jpg",
            IsFeatured = false,
            IsActive = true,
            CreatedAt = now.AddDays(-36)
        };

        var svc7 = new Service
        {
            CategoryId = catVaccine.Id,
            Name = "Tiêm vaccine 7 bệnh cho Chó",
            Description = "Vaccine nhập khẩu chính hãng phòng Care, Parvo, Viêm gan, Phó cúm, Lepto kèm sổ theo dõi điện tử.",
            Price = 280000,
            DurationMinutes = 30,
            PetTypeTarget = "Dog",
            ImageUrl = "/images/service-vaccine.jpg",
            IsFeatured = true,
            IsActive = true,
            CreatedAt = now.AddDays(-35)
        };

        var svc8 = new Service
        {
            CategoryId = catVaccine.Id,
            Name = "Tiêm vaccine 4 bệnh cho Mèo",
            Description = "Phòng bệnh giảm bạch cầu, viêm mũi khí quản truyền nhiễm, Calici và Chlamydia cho mèo.",
            Price = 260000,
            DurationMinutes = 30,
            PetTypeTarget = "Cat",
            ImageUrl = "/images/service-vaccine.jpg",
            IsFeatured = false,
            IsActive = true,
            CreatedAt = now.AddDays(-34)
        };

        var svc9 = new Service
        {
            CategoryId = catVaccine.Id,
            Name = "Tẩy giun & Phòng ký sinh trùng",
            Description = "Tẩy nội ký sinh trùng và nhỏ gáy phòng ve rận, bọ chét an toàn theo cân nặng thú cưng.",
            Price = 120000,
            DurationMinutes = 30,
            PetTypeTarget = "All",
            ImageUrl = "/images/service-vaccine.jpg",
            IsFeatured = false,
            IsActive = true,
            CreatedAt = now.AddDays(-33)
        };

        var svc10 = new Service
        {
            CategoryId = catHotel.Id,
            Name = "Phòng VIP Khách sạn Thú cưng (1 ngày)",
            Description = "Phòng riêng khử khuẩn UV, điều hòa mát mẻ, 2 bữa dinh dưỡng và 2 lần dạo chơi cùng nhân viên.",
            Price = 400000,
            DurationMinutes = 120,
            PetTypeTarget = "All",
            ImageUrl = "/images/service-hotel.jpg",
            IsFeatured = true,
            IsActive = true,
            CreatedAt = now.AddDays(-32)
        };

        var svc11 = new Service
        {
            CategoryId = catHotel.Id,
            Name = "Trông giữ ban ngày & Vui chơi (Daycare)",
            Description = "Không gian vận động có giám sát dành cho thú cưng trong ngày khi chủ bận công tác.",
            Price = 220000,
            DurationMinutes = 120,
            PetTypeTarget = "All",
            ImageUrl = "/images/service-hotel.jpg",
            IsFeatured = false,
            IsActive = true,
            CreatedAt = now.AddDays(-31)
        };

        var svc12 = new Service
        {
            CategoryId = catSpa.Id,
            Name = "Liệu trình Spa bùn khoáng & Massage thư giãn",
            Description = "Ủ bùn khoáng biển chết dưỡng ẩm da lông, ngâm bồn sục ozone và massage giảm căng thẳng cơ khớp.",
            Price = 850000,
            DurationMinutes = 120,
            PetTypeTarget = "All",
            ImageUrl = "/images/service-spa.jpg",
            IsFeatured = true,
            IsActive = true,
            CreatedAt = now.AddDays(-30)
        };

        db.Services.AddRange(svc1, svc2, svc3, svc4, svc5, svc6, svc7, svc8, svc9, svc10, svc11, svc12);
        await db.SaveChangesAsync();

        // 4. Pets (6 pets: 4 for khachhang, 2 for hoa.nguyen)
        var petMilo = new Pet
        {
            OwnerId = khachHang.Id,
            Name = "Milo",
            Species = "Chó",
            Breed = "Corgi Pembroke",
            Gender = "Đực",
            BirthDate = new DateOnly(2024, 3, 15),
            WeightKg = 11.50m,
            Color = "Vàng trắng",
            MedicalNotes = "Nhạy cảm với xà phòng hương liệu mạnh, thích bánh thưởng vị cá hồi.",
            AvatarUrl = "/images/pet-corgi.jpg",
            IsActive = true,
            CreatedAt = now.AddDays(-28)
        };

        var petBong = new Pet
        {
            OwnerId = khachHang.Id,
            Name = "Bông",
            Species = "Mèo",
            Breed = "Mèo Anh lông ngắn (ALN)",
            Gender = "Cái",
            BirthDate = new DateOnly(2024, 8, 20),
            WeightKg = 4.20m,
            Color = "Xám xanh",
            MedicalNotes = "Hơi nhát người lạ, cần giữ nhẹ nhàng khi cắt móng.",
            AvatarUrl = "/images/pet-aln.jpg",
            IsActive = true,
            CreatedAt = now.AddDays(-26)
        };

        var petLucky = new Pet
        {
            OwnerId = khachHang.Id,
            Name = "Lucky",
            Species = "Chó",
            Breed = "Golden Retriever",
            Gender = "Đực",
            BirthDate = new DateOnly(2023, 5, 10),
            WeightKg = 26.80m,
            Color = "Vàng kem",
            MedicalNotes = "Khỏe mạnh, thân thiện, đã tiêm đầy đủ các mũi cơ bản.",
            AvatarUrl = "/images/pet-golden.jpg",
            IsActive = true,
            CreatedAt = now.AddDays(-25)
        };

        var petMochi = new Pet
        {
            OwnerId = khachHang.Id,
            Name = "Mochi",
            Species = "Mèo",
            Breed = "Munchkin",
            Gender = "Cái",
            BirthDate = new DateOnly(2025, 1, 12),
            WeightKg = 3.10m,
            Color = "Tam thể",
            MedicalNotes = "Cần theo dõi lịch tẩy giun định kỳ 3 tháng/lần.",
            AvatarUrl = "/images/pet-munchkin.jpg",
            IsActive = true,
            CreatedAt = now.AddDays(-22)
        };

        var petCaPhe = new Pet
        {
            OwnerId = hoaNguyen.Id,
            Name = "Cà Phê",
            Species = "Chó",
            Breed = "Poodle Toy",
            Gender = "Đực",
            BirthDate = new DateOnly(2024, 6, 5),
            WeightKg = 4.80m,
            Color = "Nâu đỏ",
            MedicalNotes = "Lông xoăn dày, cần chải kỹ trước khi tắm.",
            AvatarUrl = "/images/pet-poodle.jpg",
            IsActive = true,
            CreatedAt = now.AddDays(-20)
        };

        var petNang = new Pet
        {
            OwnerId = hoaNguyen.Id,
            Name = "Nắng",
            Species = "Mèo",
            Breed = "Ragdoll",
            Gender = "Cái",
            BirthDate = new DateOnly(2024, 11, 1),
            WeightKg = 4.50m,
            Color = "Trắng kem",
            MedicalNotes = "Dị ứng nhẹ với thức ăn hải sản.",
            AvatarUrl = "/images/pet-ragdoll.jpg",
            IsActive = true,
            CreatedAt = now.AddDays(-18)
        };

        db.Pets.AddRange(petMilo, petBong, petLucky, petMochi, petCaPhe, petNang);
        await db.SaveChangesAsync();

        // 5. Appointments (9 appointments covering Completed x5, InProgress, Confirmed, Pending, Cancelled)
        static string MakeCode(DateOnly date, int seq) => $"PC-{date:yyyyMMdd}-{seq:D3}";

        var appt1 = new Appointment
        {
            BookingCode = MakeCode(today.AddDays(-5), 1),
            CustomerId = khachHang.Id,
            PetId = petMilo.Id,
            StaffId = spaLan.Id,
            AppointmentDate = today.AddDays(-5),
            TimeSlot = "09:30",
            TotalDurationMinutes = 135,
            TotalPrice = 530000,
            Status = "Completed",
            CustomerNotes = "Tỉa gọn lông vùng chân và mông cho Milo.",
            StaffNotes = "Bé ngoan, hợp tác tốt. Đã dùng sữa tắm dịu nhẹ.",
            CreatedAt = now.AddDays(-7),
            UpdatedAt = now.AddDays(-5)
        };
        appt1.Items.Add(new AppointmentItem { ServiceId = svc1.Id, Quantity = 1, UnitPrice = svc1.Price, DurationMinutes = svc1.DurationMinutes });
        appt1.Items.Add(new AppointmentItem { ServiceId = svc2.Id, Quantity = 1, UnitPrice = svc2.Price, DurationMinutes = svc2.DurationMinutes });

        var appt2 = new Appointment
        {
            BookingCode = MakeCode(today.AddDays(-4), 2),
            CustomerId = khachHang.Id,
            PetId = petBong.Id,
            StaffId = bsMinh.Id,
            AppointmentDate = today.AddDays(-4),
            TimeSlot = "10:30",
            TotalDurationMinutes = 70,
            TotalPrice = 460000,
            Status = "Completed",
            CustomerNotes = "Khám định kỳ và tiêm nhắc lại vaccine cho Bông.",
            StaffNotes = "Nhiệt độ 38.5°C bình thường, đã tiêm mũi nhắc 4 bệnh.",
            CreatedAt = now.AddDays(-6),
            UpdatedAt = now.AddDays(-4)
        };
        appt2.Items.Add(new AppointmentItem { ServiceId = svc4.Id, Quantity = 1, UnitPrice = svc4.Price, DurationMinutes = svc4.DurationMinutes });
        appt2.Items.Add(new AppointmentItem { ServiceId = svc8.Id, Quantity = 1, UnitPrice = svc8.Price, DurationMinutes = svc8.DurationMinutes });

        var appt3 = new Appointment
        {
            BookingCode = MakeCode(today.AddDays(-3), 3),
            CustomerId = hoaNguyen.Id,
            PetId = petCaPhe.Id,
            StaffId = spaLan.Id,
            AppointmentDate = today.AddDays(-3),
            TimeSlot = "14:30",
            TotalDurationMinutes = 120,
            TotalPrice = 850000,
            Status = "Completed",
            CustomerNotes = "Thử liệu trình spa bùn khoáng dưỡng lông.",
            StaffNotes = "Lông mượt rõ rệt sau ủ khoáng và massage.",
            CreatedAt = now.AddDays(-5),
            UpdatedAt = now.AddDays(-3)
        };
        appt3.Items.Add(new AppointmentItem { ServiceId = svc12.Id, Quantity = 1, UnitPrice = svc12.Price, DurationMinutes = svc12.DurationMinutes });

        var appt4 = new Appointment
        {
            BookingCode = MakeCode(today.AddDays(-2), 4),
            CustomerId = khachHang.Id,
            PetId = petLucky.Id,
            StaffId = bsHung.Id,
            AppointmentDate = today.AddDays(-2),
            TimeSlot = "15:30",
            TotalDurationMinutes = 90,
            TotalPrice = 650000,
            Status = "Completed",
            CustomerNotes = "Kiểm tra cao răng cho Lucky.",
            StaffNotes = "Đã cạo vôi răng siêu âm và đánh bóng sạch sẽ.",
            CreatedAt = now.AddDays(-4),
            UpdatedAt = now.AddDays(-2)
        };
        appt4.Items.Add(new AppointmentItem { ServiceId = svc6.Id, Quantity = 1, UnitPrice = svc6.Price, DurationMinutes = svc6.DurationMinutes });

        var appt5 = new Appointment
        {
            BookingCode = MakeCode(today.AddDays(-1), 5),
            CustomerId = hoaNguyen.Id,
            PetId = petNang.Id,
            StaffId = bsMinh.Id,
            AppointmentDate = today.AddDays(-1),
            TimeSlot = "08:30",
            TotalDurationMinutes = 105,
            TotalPrice = 440000,
            Status = "Completed",
            CustomerNotes = "Tắm grooming và tẩy giun định kỳ cho Nắng.",
            StaffNotes = "Hoàn tất grooming nhẹ nhàng, đã cho uống thuốc tẩy giun.",
            CreatedAt = now.AddDays(-3),
            UpdatedAt = now.AddDays(-1)
        };
        appt5.Items.Add(new AppointmentItem { ServiceId = svc3.Id, Quantity = 1, UnitPrice = svc3.Price, DurationMinutes = svc3.DurationMinutes });
        appt5.Items.Add(new AppointmentItem { ServiceId = svc9.Id, Quantity = 1, UnitPrice = svc9.Price, DurationMinutes = svc9.DurationMinutes });

        var appt6 = new Appointment
        {
            BookingCode = MakeCode(today, 6),
            CustomerId = khachHang.Id,
            PetId = petMilo.Id,
            StaffId = bsMinh.Id,
            AppointmentDate = today,
            TimeSlot = "09:30",
            TotalDurationMinutes = 30,
            TotalPrice = 280000,
            Status = "InProgress",
            CustomerNotes = "Tiêm nhắc vaccine 7 bệnh cho Milo.",
            StaffNotes = "Đang theo dõi sau tiêm tại phòng khám.",
            CreatedAt = now.AddDays(-2),
            UpdatedAt = now
        };
        appt6.Items.Add(new AppointmentItem { ServiceId = svc7.Id, Quantity = 1, UnitPrice = svc7.Price, DurationMinutes = svc7.DurationMinutes });

        var appt7 = new Appointment
        {
            BookingCode = MakeCode(today, 7),
            CustomerId = hoaNguyen.Id,
            PetId = petCaPhe.Id,
            StaffId = spaLan.Id,
            AppointmentDate = today,
            TimeSlot = "14:30",
            TotalDurationMinutes = 90,
            TotalPrice = 350000,
            Status = "Confirmed",
            CustomerNotes = "Tỉa dáng Teddy Bear cho Cà Phê.",
            StaffNotes = "Đã xếp lịch chuyên viên Lan.",
            CreatedAt = now.AddDays(-1),
            UpdatedAt = now
        };
        appt7.Items.Add(new AppointmentItem { ServiceId = svc2.Id, Quantity = 1, UnitPrice = svc2.Price, DurationMinutes = svc2.DurationMinutes });

        var appt8 = new Appointment
        {
            BookingCode = MakeCode(today.AddDays(2), 8),
            CustomerId = khachHang.Id,
            PetId = petMochi.Id,
            StaffId = null,
            AppointmentDate = today.AddDays(2),
            TimeSlot = "10:30",
            TotalDurationMinutes = 70,
            TotalPrice = 320000,
            Status = "Pending",
            CustomerNotes = "Khám tổng quát và tẩy giun cho Mochi.",
            CreatedAt = now,
            UpdatedAt = now
        };
        appt8.Items.Add(new AppointmentItem { ServiceId = svc4.Id, Quantity = 1, UnitPrice = svc4.Price, DurationMinutes = svc4.DurationMinutes });
        appt8.Items.Add(new AppointmentItem { ServiceId = svc9.Id, Quantity = 1, UnitPrice = svc9.Price, DurationMinutes = svc9.DurationMinutes });

        var appt9 = new Appointment
        {
            BookingCode = MakeCode(today.AddDays(-2), 9),
            CustomerId = khachHang.Id,
            PetId = petBong.Id,
            StaffId = spaLan.Id,
            AppointmentDate = today.AddDays(-2),
            TimeSlot = "16:30",
            TotalDurationMinutes = 120,
            TotalPrice = 220000,
            Status = "Cancelled",
            CustomerNotes = "Gửi Daycare buổi chiều.",
            StaffNotes = "Khách hàng đổi lịch sang tuần sau.",
            CreatedAt = now.AddDays(-4),
            UpdatedAt = now.AddDays(-3)
        };
        appt9.Items.Add(new AppointmentItem { ServiceId = svc11.Id, Quantity = 1, UnitPrice = svc11.Price, DurationMinutes = svc11.DurationMinutes });

        db.Appointments.AddRange(appt1, appt2, appt3, appt4, appt5, appt6, appt7, appt8, appt9);
        await db.SaveChangesAsync();

        // 6. HealthRecords (8 records including 3 upcoming NextDueDate reminders)
        var hr1 = new HealthRecord
        {
            PetId = petMilo.Id,
            AppointmentId = appt1.Id,
            StaffId = spaLan.Id,
            RecordType = "GroomingNote",
            Title = "Grooming & Cắt tỉa lông mùa đông",
            Diagnosis = "Da sạch, không có ve rận hay nấm da.",
            Treatment = "Tắm thảo dược dịu nhẹ, tỉa gọn lông bàn chân và vùng bụng.",
            WeightKg = 11.50m,
            NextDueDate = today.AddDays(25),
            RecordedAt = now.AddDays(-5)
        };

        var hr2 = new HealthRecord
        {
            PetId = petBong.Id,
            AppointmentId = appt2.Id,
            StaffId = bsMinh.Id,
            RecordType = "Vaccination",
            Title = "Tiêm nhắc vaccine 4 bệnh FVRCP",
            Diagnosis = "Sức khỏe ổn định, niêm mạc hồng hào, thân nhiệt 38.5°C.",
            Treatment = "Tiêm 1 liều vaccine 4 bệnh cho mèo (lô VN-2026-08).",
            WeightKg = 4.20m,
            NextDueDate = today.AddDays(360),
            RecordedAt = now.AddDays(-4)
        };

        var hr3 = new HealthRecord
        {
            PetId = petCaPhe.Id,
            AppointmentId = appt3.Id,
            StaffId = spaLan.Id,
            RecordType = "GroomingNote",
            Title = "Spa bùn khoáng phục hồi lông xoăn",
            Diagnosis = "Lông hơi khô phần đuôi, da khỏe.",
            Treatment = "Ủ khoáng dưỡng ẩm 20 phút, massage thư giãn.",
            WeightKg = 4.80m,
            NextDueDate = null,
            RecordedAt = now.AddDays(-3)
        };

        var hr4 = new HealthRecord
        {
            PetId = petLucky.Id,
            AppointmentId = appt4.Id,
            StaffId = bsHung.Id,
            RecordType = "Checkup",
            Title = "Cạo vôi răng & Kiểm tra nha khoa",
            Diagnosis = "Cao răng độ 1 ở răng hàm trên, nướu không viêm.",
            Treatment = "Cạo vôi siêu âm, đánh bóng men răng và hướng dẫn chải răng tại nhà.",
            WeightKg = 26.80m,
            NextDueDate = today.AddDays(180),
            RecordedAt = now.AddDays(-2)
        };

        var hr5 = new HealthRecord
        {
            PetId = petNang.Id,
            AppointmentId = appt5.Id,
            StaffId = bsMinh.Id,
            RecordType = "Deworming",
            Title = "Tẩy giun định kỳ quý IV",
            Diagnosis = "Tiêu hóa bình thường, phân khuôn đẹp.",
            Treatment = "Uống 1 viên Drontal Cat theo cân nặng 4.5kg.",
            WeightKg = 4.50m,
            NextDueDate = today.AddDays(14), // Upcoming reminder 1
            RecordedAt = now.AddDays(-1)
        };

        var hr6 = new HealthRecord
        {
            PetId = petMochi.Id,
            AppointmentId = null,
            StaffId = bsMinh.Id,
            RecordType = "Vaccination",
            Title = "Tiêm vaccine 4 bệnh mũi 1 cho Mochi",
            Diagnosis = "Mèo con phát triển tốt, ăn uống bình thường.",
            Treatment = "Đã tiêm mũi 1, hẹn tái chủng mũi 2.",
            WeightKg = 3.10m,
            NextDueDate = today.AddDays(5), // Upcoming reminder 2
            RecordedAt = now.AddDays(-16)
        };

        var hr7 = new HealthRecord
        {
            PetId = petMilo.Id,
            AppointmentId = null,
            StaffId = bsHung.Id,
            RecordType = "Deworming",
            Title = "Tẩy giun & Phòng ve rận",
            Diagnosis = "Không phát hiện ký sinh trùng ngoài da.",
            Treatment = "Nhỏ gáy phòng ve rận định kỳ.",
            WeightKg = 11.40m,
            NextDueDate = today.AddDays(9), // Upcoming reminder 3
            RecordedAt = now.AddDays(-21)
        };

        var hr8 = new HealthRecord
        {
            PetId = petLucky.Id,
            AppointmentId = null,
            StaffId = bsMinh.Id,
            RecordType = "Checkup",
            Title = "Khám dinh dưỡng & Xương khớp",
            Diagnosis = "Khớp háng vận động linh hoạt, thể trạng cân đối.",
            Treatment = "Duy trì bổ sung Omega-3 và glucosamine liều phòng ngừa.",
            WeightKg = 26.50m,
            NextDueDate = null,
            RecordedAt = now.AddDays(-35)
        };

        db.HealthRecords.AddRange(hr1, hr2, hr3, hr4, hr5, hr6, hr7, hr8);
        await db.SaveChangesAsync();

        // 7. Reviews (5 reviews linked to the 5 Completed appointments)
        var rev1 = new Review
        {
            AppointmentId = appt1.Id,
            CustomerId = khachHang.Id,
            ServiceId = svc2.Id,
            Rating = 5,
            Comment = "Chị Lan cắt tỉa cho Milo rất khéo, dáng tròn xinh mà bé không hề bị stress.",
            CreatedAt = now.AddDays(-5)
        };

        var rev2 = new Review
        {
            AppointmentId = appt2.Id,
            CustomerId = khachHang.Id,
            ServiceId = svc4.Id,
            Rating = 5,
            Comment = "Bác sĩ Minh khám rất nhẹ nhàng và giải thích kỹ lịch tiêm tiếp theo cho Bông.",
            CreatedAt = now.AddDays(-4)
        };

        var rev3 = new Review
        {
            AppointmentId = appt3.Id,
            CustomerId = hoaNguyen.Id,
            ServiceId = svc12.Id,
            Rating = 5,
            Comment = "Gói spa bùn khoáng tuyệt vời! Bé Cà Phê về nhà lông mềm mịn và thơm rất dễ chịu.",
            CreatedAt = now.AddDays(-3)
        };

        var rev4 = new Review
        {
            AppointmentId = appt4.Id,
            CustomerId = khachHang.Id,
            ServiceId = svc6.Id,
            Rating = 4,
            Comment = "Phòng khám sạch sẽ, bác sĩ Hùng làm răng nhanh và cẩn thận, hết hẳn mùi hôi miệng.",
            CreatedAt = now.AddDays(-2)
        };

        var rev5 = new Review
        {
            AppointmentId = appt5.Id,
            CustomerId = hoaNguyen.Id,
            ServiceId = svc3.Id,
            Rating = 5,
            Comment = "Nhân viên rất hiểu tâm lý mèo, bé Nắng vốn nhát nhưng vẫn hợp tác suốt buổi.",
            CreatedAt = now.AddDays(-1)
        };

        db.Reviews.AddRange(rev1, rev2, rev3, rev4, rev5);
        await db.SaveChangesAsync();
    }
}
