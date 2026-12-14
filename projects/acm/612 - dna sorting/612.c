#include <stdio.h>
#include <stdlib.h>

int comp(const void* a, const void* b)
{
	char x = ((char*)a)[127];
	char y = ((char*)b)[127];
	if (x < y)
		return -1;
	if (x > y)
		return 1;
	return 0;
}

int main()
{
	char data[128][128] = {0};

	int numDataSets = 0;
	int stringLength = 0;
	int numLines = 0;

	scanf("%d", &numDataSets);
	for(int w = 0; w < numDataSets; w++)
	{
		scanf("%d %d", &stringLength, &numLines);
		//printf("%d %d %d\n", numDataSets, stringLength, numLines);
		fgets(data[0], sizeof(data[0]), stdin);

		for( int x = 0; x < numLines; x++ )
		{
			fgets(data[x], stringLength+2, stdin);
			//printf("[%d,%d] %s", w, x, data[x]);

			int count = 0;
			for(int y = 0; y < stringLength; y++)
			{
				for(int z = y+1; z < stringLength; z++)
				{
					if (data[x][y] > data[x][z])
					{
						count++;
					}
				}
			}
	
			data[x][127] = count;
			//printf("%d\n", count);
		}

		qsort(data, numLines, 128, comp);

		for(int j = 0; j < numLines; j++)
		{
			printf("%s", data[j]);
		}
		printf("\n");
	}
}
