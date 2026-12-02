using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC.Data;
using Projeto_Bibliotec_MVC.Models;

namespace Projeto_Bibliotec_MVC.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly IPasswordHasher<Usuario> _passwordHasher;
    public UsuarioController(AppDbContext context, IWebHostEnvironment environment, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _environment = environment;
        _passwordHasher = passwordHasher;
    }
    private async Task CarregarCursos()
    {
        ViewBag.Cursos = await _context.Curso.OrderBy(c => c.Nome).ToListAsync();
    }
    [HttpGet]
    public async Task<IActionResult> Cadastrar()
    {
        await CarregarCursos();
        return View(new CadastrarUsuarioViewModel());
    }
    [HttpPost]
    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if (model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("TipoUsuario", "Tipo de usuario inválido.");
        }
        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email);
        if (emailExiste)
        {
            ModelState.AddModelError("Email", "Este email já está cadastrado.");
        }
        if (model.TipoUsuario == "Aluno")
        {
            if (string.IsNullOrWhiteSpace(model.Matricula))
            {
                ModelState.AddModelError("Matricula", "Informe a matrícula.");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);
                if (matriculaExiste)
                {
                    ModelState.AddModelError("Matricula", "Esta matricula já está cadastrada.");
                }
            }
            if (!model.DataNascimento.HasValue)
            {
                ModelState.AddModelError("DataNascimento", "Informe a data de nascimento.");
            }
            else if (model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "Data de nascimento inválida.");
            }
            else
            {
                bool cursoEsiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);
                if (cursoEsiste)
                {
                    ModelState.AddModelError("Curso", "Selecione um curso válido.");
                }
            }
        }
        if (model.TipoUsuario == "Administrador")
        {
            if (string.IsNullOrWhiteSpace(model.NIF))
            {
                ModelState.AddModelError("NIF", "Informe o NIF.");
            }
            else
            {
                bool nifExiste = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);
                if (nifExiste)
                {
                    ModelState.AddModelError("NIF", "Este NIF já está cadastrado.");
                }
            }
        }
        if (model.Foto != null)
        {
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();
            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".gif" };
            if (!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Foto", "Formato de imagem não inválido.");
            }
        }
        if (!ModelState.IsValid)
        {
            await CarregarCursos();
            return View(model);
        }
        Usuario usuario = new Usuario
        {
            Nome = model.Nome,
            Email = model.Email,
            DataCadastro = DateTime.Now,
            Excluido = false
        };
        usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);
        if (model.Foto != null)
        {
            var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios");
            Directory.CreateDirectory(pasta);
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();
            var nomeArquivo = Guid.NewGuid().ToString() + extensao;
            var caminhoArquivo = Path.Combine(pasta, nomeArquivo);
            using (var stream = new FileStream(caminhoArquivo, FileMode.Create))
            {
                await model.Foto.CopyToAsync(stream);
            }
            usuario.CaminhoFoto = "/imgs/usuarios/" + nomeArquivo;
        }
        _context.Usuario.Add(usuario);
        if (model.TipoUsuario == "Aluno")
        {
            Aluno aluno = new Aluno
            {
                IdAlunoNavigation = usuario,
                Matricula = model.Matricula!,
                Celular = model.Celular,
                DataNascimento = model.DataNascimento!.Value,
                IdCurso = model.IdCurso!.Value,
                EmailVerificado = false
            };
            _context.Aluno.Add(aluno);
        }
        if (model.TipoUsuario == "Administrador")
        {
            Administrador administrador = new Administrador
            {
                IdAdministradorNavigation = usuario,
                NIF = model.NIF!,
                NivelAcesso = 1
            };
            _context.Administrador.Add(administrador);
        }
        await _context.SaveChangesAsync();
        TempData["Sucesso"] = "Usuario cadastrado com sucesso!";
        return RedirectToAction("Index");
    }
    [HttpGet]
    public async Task<IActionResult> Index(string? busca, int? idCurso, string? tipoUsuario, bool? excluido)
    {
        var consulta = _context.Usuario
            .Include(u => u.Aluno)
                .ThenInclude(a => a!.IdCursoNavigation)
            .Include(u => u.Administrador)
            .AsQueryable();
        
        if(!string.IsNullOrWhiteSpace(busca))
        {
            consulta = consulta.Where(u => u.Nome.Contains(busca) || u.Email.Contains(busca)|| (u.Aluno != null && u.Aluno.IdCursoNavigation.Nome.Contains(busca)));
        }
        if(idCurso.HasValue)
        {
            consulta = consulta.Where(u => u.Aluno != null && u.Aluno.IdCurso == idCurso.Value);
        }
        if(tipoUsuario == "Aluno")
        {
            consulta = consulta.Where(u => u.Aluno != null);
        }
        else if(tipoUsuario == "Administrador")
        {
            consulta = consulta.Where(u => u.Administrador != null);
        }
        if(excluido.HasValue)
        {
            consulta = consulta.Where(u => u.Excluido == excluido.Value);
        }
        await CarregarCursos();
        ViewBag.Busca = busca;
        ViewBag.IdCurso = idCurso;
        ViewBag.TipoUsuario = tipoUsuario;
        ViewBag.Excluido = excluido;
        var usuarios = await consulta
            .OrderBy(u => u.Nome)
            .ToListAsync();
        return View(usuarios);
    }
}