using System.Text;
using FEntwumS.SVNRExtension.Asm.Entities;

namespace FEntwumS.SVNRExtension.Asm;

/// <summary>
/// Schreibt ein assembliertes Programm als VHDL-Package. Die Namen (svnr_memory_image,
/// mem_init_image, mem_type, address_size) sind fest: svnr_mem.vhd greift darauf zu.
/// </summary>
public static class VhdlMemoryImage
{
    public static string Create(SvnrProgram program)
    {
        var instructions = program.Instructions.ToDictionary(instruction => (int)instruction.WordAddress);
        var vhdl = new StringBuilder();

        vhdl.Append(
            """
            library ieee;
            use ieee.std_logic_1164.all;

            package svnr_memory_image is
                constant address_size : integer := 10;  -- ram_address width
                type mem_type is array (0 to (2**address_size)-1) of std_logic_vector(15 downto 0);

                constant mem_init_image : mem_type := (

            """);

        for (var address = 0; address < program.Words.Count; address++)
        {
            var separator = address < program.Words.Count - 1 ? "," : string.Empty;
            vhdl.Append($"        {address} => x\"{program.Words[address]:x4}\"{separator}");

            // Nur Adresse und Befehl, nicht der Kommentar aus der .asm: Umlaute darin waeren
            // UTF-8, und VHDL-Quelltext ist Latin-1.
            if (instructions.TryGetValue(address, out var instruction))
                vhdl.Append(instruction.IsInstruction
                    ? $" -- {address:x4}: {instruction.Mnemonic} {instruction.Operand:x2}"
                    : $" -- {address:x4}");

            vhdl.Append('\n');
        }

        vhdl.Append("    );\n\nend svnr_memory_image;\n");

        return vhdl.Replace("\r\n", "\n").ToString();
    }
}
