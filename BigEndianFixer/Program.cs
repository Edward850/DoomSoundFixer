/*Copyright (c) Edward Richardson 2026

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction...*/

// [Edward] A simple project that fixes some weird Doom Sounds that are in Big Endian format.
// Get the command line arguments, each entry is a file to fix.
for (int i = 0; i < args.Length; i++)
{
    string filePath = args[i];
    if (!File.Exists(filePath))
    {
        Console.WriteLine($"File not found: {filePath}");
        continue;
    }
    Console.WriteLine($"Processing file: {filePath}");
    byte[] fileBytes = File.ReadAllBytes(filePath);
    if (fileBytes == null)
    {
        Console.WriteLine("Failed to read file bytes, skipping...");
        continue;
    }

    bool didWeFixSomething = false;

    // The DMX header format is
    // 0x00 Unsigned 16bit Format Number (must be 3)
    // 0x02 Unsigned 16bit Sample Rate
    // 0x04 Unsigned 32bit Sample Count + 32 pad bytes 
    ushort formatNumber = BitConverter.ToUInt16(fileBytes, 0);
    ushort sampleRate = BitConverter.ToUInt16(fileBytes, 2);
    UInt32 sampleCount = BitConverter.ToUInt32(fileBytes, 4);

    if (formatNumber == 768)
    {
        Console.WriteLine("Fixing format number {0} -> 3", formatNumber);
        didWeFixSomething = true;
        formatNumber = 3;
    }
    else if(formatNumber != 3)
    {
        Console.WriteLine("Format number {0} is strange, skipping...", formatNumber);
        continue;
    }

    // Check if the sample rate is a multiple of 11025, if not, then try flipping it.
    // Won't catch every case but we can be sure that in most cases the expectation is that the sample rate is a multiple of 11025.
    double sampleRateDivided = sampleRate / 11025.0;
    if (sampleRateDivided != Math.Floor(sampleRateDivided))
    {
        ushort tempSampleRate = (ushort)((sampleRate << 8) | (sampleRate >> 8));
        Console.WriteLine("Fixing sample rate {0} -> {1}", sampleRate, tempSampleRate);
        sampleRateDivided = tempSampleRate / 11025.0;
        if (sampleRateDivided != Math.Floor(sampleRateDivided))
        {
            Console.WriteLine("Sample rate is still weird ({0}) after fixing, ignoring.", tempSampleRate);
        }
        else
        {
            didWeFixSomething = true;
            sampleRate = tempSampleRate;
        }
    }

    // Check if the number of samples are in the range of the file size, if not, then try flipping it.
    if(sampleCount > fileBytes.Length)
    {
        UInt32 tempSampleCount = (UInt32)((sampleCount << 24) | ((sampleCount << 8) & 0x00FF0000) | ((sampleCount >> 8) & 0x0000FF00) | (sampleCount >> 24));
        Console.WriteLine("Fixing sample count {0} -> {1}", sampleCount, tempSampleCount);
        didWeFixSomething = true;
        // Flip the endianess of the sample count
        if (tempSampleCount > fileBytes.Length)
        {
            // We'll calculate a new sample count based on the file size, minus the header size of 8 bytes.
            sampleCount = (UInt32)(fileBytes.Length - 8);
            Console.WriteLine("Sample count is still invalid ({0}) after fixing, calculating new sample count based on file size ({1})", tempSampleCount, sampleCount);
        }
        else
        {
            sampleCount = tempSampleCount;
        }
    }

    // We have done all changes, write them back to the file if we fixed something.
    if(didWeFixSomething)
    {
        Console.WriteLine("Writing changes back to file...");
        Array.Copy(BitConverter.GetBytes(formatNumber), 0, fileBytes, 0, 2);
        Array.Copy(BitConverter.GetBytes(sampleRate), 0, fileBytes, 2, 2);
        Array.Copy(BitConverter.GetBytes(sampleCount), 0, fileBytes, 4, 4);
        File.WriteAllBytes(filePath, fileBytes);
    }
    else
    {
        Console.WriteLine("No changes needed for this file.");
    }
}

Console.WriteLine("Finished!");
