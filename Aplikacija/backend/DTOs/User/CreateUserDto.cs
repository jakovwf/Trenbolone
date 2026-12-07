namespace TrenboloneAPI.DTOs
{

    

    public class CreateUserDto
    {
        [Required(ErrorMessage = "Korisnicko ime je obavezno.")]
        [MinLength(3, ErrorMessage = "Korisnicko ime mora imati najmanje 3 karaktera.")]
        [MaxLength(32, ErrorMessage = "Korisnicko ime moze imati najvise 32 karaktera.")]
        [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Korisnicko ime moze sadrzati samo slova, brojeve, tacku, donju crtu i crticu.")]
        public required string username{get;set;}

        [Required(ErrorMessage = "Email je obavezan.")]
        [EmailAddress(ErrorMessage = "Unesite ispravnu email adresu.")]
        [MaxLength(254, ErrorMessage = "Email moze imati najvise 254 karaktera.")]
        public required string email{get;set;}

        [Required(ErrorMessage = "Lozinka je obavezna.")]
        [MinLength(8, ErrorMessage = "Lozinka mora imati najmanje 8 karaktera.")]
        [MaxLength(128, ErrorMessage = "Lozinka moze imati najvise 128 karaktera.")]
        public required string password{get;set;}

        [Required(ErrorMessage = "Tip korisnika je obavezan.")]
        [MaxLength(20, ErrorMessage = "Tip korisnika moze imati najvise 20 karaktera.")]
        public required string type{get;set;}

        [Required(ErrorMessage = "Ime je obavezno.")]
        [MinLength(2, ErrorMessage = "Ime mora imati najmanje 2 karaktera.")]
        [MaxLength(80, ErrorMessage = "Ime moze imati najvise 80 karaktera.")]
        public required string first_name{get;set;}

        [Required(ErrorMessage = "Prezime je obavezno.")]
        [MinLength(2, ErrorMessage = "Prezime mora imati najmanje 2 karaktera.")]
        [MaxLength(80, ErrorMessage = "Prezime moze imati najvise 80 karaktera.")]
        public required string last_name{get;set;}

        [Required(ErrorMessage = "Broj telefona je obavezan.")]
        [MaxLength(32, ErrorMessage = "Broj telefona moze imati najvise 32 karaktera.")]
        [RegularExpression(@"^\+?[0-9][0-9\s\-()]{6,30}$", ErrorMessage = "Format broja telefona nije ispravan.")]
        public required string phonenumber{get;set;}

        [MaxLength(200, ErrorMessage = "Adresa moze imati najvise 200 karaktera.")]
        public string? adresa{get;set;}
    }
}
