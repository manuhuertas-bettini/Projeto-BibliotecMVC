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
            else if(model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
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
    }
}